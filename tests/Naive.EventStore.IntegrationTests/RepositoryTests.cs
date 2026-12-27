using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Naive.EventStore.PostgreSQL;
using Npgsql;
using Shouldly;
using Xunit;

namespace Naive.EventStore.IntegrationTests;

public sealed partial class StorageTests
{
    private sealed record OrderCreated(Guid Id) : DomainEvent;

    private sealed class Order : Aggregate<Guid>
    {
        public void Create(Guid id) => Apply(new OrderCreated(id));

        protected override void When(DomainEvent @event) => Handle((dynamic)@event);

        private void Handle(OrderCreated created) => Id = created.Id;
        private void Handle(DomainEvent unknown) => throw new InvalidOperationException(unknown.GetType().Name);
    }

    [Fact]
    public async Task MinimalRegistrationReplaysWithoutSnapshotsOrEnrichers()
    {
        var services = new ServiceCollection();
        services.AddEventStore(store => store
            .UsePostgreSql(database.ConnectionString)
            .AddAggregate<Order, Guid>(order => order
                .UseStreamId(id => $"order-{id}")
                .AddEvent<OrderCreated>("order-created")));
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAggregateRepository<Order, Guid>>();
        var orderId = Guid.NewGuid();
        var order = new Order();
        order.Create(orderId);
        await repository.SaveAsync(order, Token);
        var restored = await repository.GetAsync(orderId, Token);
        restored.Id.ShouldBe(orderId);
        restored.Version.ShouldBe(new StreamVersion(1));
        await repository.SaveAsync(restored, Token);
        restored.Version.ShouldBe(new StreamVersion(1));
        (await repository.ExistsAsync(orderId, Token)).ShouldBeTrue();
    }

    private sealed record Added(Guid Id, int Amount) : DomainEvent;

    private sealed class Cart : Aggregate<Guid>
    {
        public int Total { get; private set; }
        public int ReplayCount { get; private set; }

        public void Add(Guid id, int amount) => Apply(new Added(id, amount));

        protected override void When(DomainEvent @event)
        {
            var added = (Added)@event;
            Id = added.Id;
            Total += added.Amount;
            ReplayCount++;
        }

        public static Cart Restore(Guid id, int total) => new() { Id = id, Total = total };
    }

    private sealed class Events : JsonEventConverter<Cart>
    {
        public Events() => Register<Added>("added");
    }

    private sealed class Snapshots : ISnapshotConverter<Cart>
    {
        private sealed record State(Guid Id, int Total);

        public string Serialize(Cart aggregate) =>
            JsonSerializer.Serialize(new State(aggregate.Id, aggregate.Total));

        public Cart? Deserialize(string data)
        {
            var state = JsonSerializer.Deserialize<State>(data);
            return state == null ? null : Cart.Restore(state.Id, state.Total);
        }
    }

    private sealed class BrokenSnapshots : ISnapshotConverter<Cart>
    {
        public string Serialize(Cart aggregate) => throw new JsonException();
        public Cart Deserialize(string data) => throw new JsonException();
    }

    private sealed class TestLogger<T>(List<LogLevel> levels) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) => levels.Add(logLevel);
    }

    private sealed class First : IMetadataEnricher
    {
        public int Calls { get; private set; }
        public void Enrich(IDictionary<string, string> metadata)
        {
            Calls++;
            metadata["actor"] = "first";
        }
    }

    private sealed class Second : IMetadataEnricher
    {
        public void Enrich(IDictionary<string, string> metadata) => metadata["actor"] += "-second";
    }

    private sealed class RoutingFactory(NpgsqlDataSource dataSource) : IEventStoreConnectionFactory
    {
        public List<StreamId> Requests { get; } = [];

        public ValueTask<NpgsqlConnection> OpenConnectionAsync(StreamId streamId, CancellationToken cancellationToken)
        {
            Requests.Add(streamId);
            return dataSource.OpenConnectionAsync(cancellationToken);
        }
    }

    [Fact]
    public async Task RepositoryReplaysSnapshotTailAndExactHistoricalVersions()
    {
        var id = Guid.NewGuid();
        await using var source = NpgsqlDataSource.Create(database.ConnectionString);
        await using var provider = new ServiceCollection()
            .AddSingleton(source)
            .AddEventStore(b => b.UsePostgreSql<RoutingFactory>()
                .AddMetadataEnricher<First>()
                .AddMetadataEnricher<Second>()
                .AddAggregate<Cart, Guid>(a => a
                    .UseStreamId(key => $"cart-{key}")
                    .UseEventConverter<Events>()
                    .UseSnapshotting<Snapshots>(every: 2)))
            .BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var repo = services.GetRequiredService<IAggregateRepository<Cart, Guid>>();
        (await repo.FindAsync(id, Token)).ShouldBeNull();
        await Should.ThrowAsync<AggregateNotFoundException>(() => repo.GetAsync(id, Token));

        var cart = new Cart();
        cart.Add(id, 1);
        cart.Add(id, 2);
        await repo.SaveAsync(cart, Token);
        cart.Version.Value.ShouldBe(2);
        await repo.SaveAsync(cart, Token);
        var enricher = services.GetServices<IMetadataEnricher>().OfType<First>().Single();
        enricher.Calls.ShouldBe(1);

        cart.Add(id, 4);
        await repo.SaveAsync(cart, Token);
        var current = await repo.GetAsync(id, Token);
        current.Total.ShouldBe(7);
        current.ReplayCount.ShouldBe(1);
        current.Version.Value.ShouldBe(3);
        (await repo.GetAsync(id, new StreamVersion(1), Token)).Total.ShouldBe(1);
        (await repo.GetAsync(id, new StreamVersion(2), Token)).ReplayCount.ShouldBe(0);
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => repo.GetAsync(id, new StreamVersion(4), Token));
        var key = new StreamId($"cart-{id}");
        var events = await services.GetRequiredService<IEventStore>().ReadAsync(key, Token);
        events.ShouldAllBe(e => e.Metadata["actor"] == "first-second");
        var factory = (RoutingFactory)services.GetRequiredService<IEventStoreConnectionFactory>();
        factory.Requests.ShouldAllBe(request => request == key);

        cart.Add(id, 1);
        current.Add(id, 2);
        await repo.SaveAsync(cart, Token);
        await Should.ThrowAsync<OptimisticConcurrencyException>(() => repo.SaveAsync(current, Token));
        current.Version.Value.ShouldBe(3);
        await Should.ThrowAsync<OptimisticConcurrencyException>(() => repo.SaveAsync(current, Token));
    }

    [Theory]
    [InlineData(null, LogLevel.Warning)]
    [InlineData(LogLevel.Error, LogLevel.Error)]
    [InlineData(LogLevel.None, LogLevel.None)]
    public async Task SnapshotFailureIsRecoverableAndUsesConfiguredLevel(LogLevel? configured, LogLevel expected)
    {
        var levels = new List<LogLevel>();
        var id = Guid.NewGuid();
        await using var source = NpgsqlDataSource.Create(database.ConnectionString);
        await using (var provider = new ServiceCollection()
            .AddSingleton(levels)
            .AddSingleton(typeof(ILogger<>), typeof(TestLogger<>))
            .AddEventStore(b => b.UsePostgreSql(source)
                .AddAggregate<Cart, Guid>(a => a
                    .UseStreamId(key => key.ToString())
                    .AddEvent<Added>("added")
                    .UseSnapshotting<BrokenSnapshots>(
                        1,
                        configured.HasValue ? o => o.LogLevel = configured.Value : null)))
            .BuildServiceProvider())
        {
            var repo = provider.GetRequiredService<IAggregateRepository<Cart, Guid>>();
            var cart = new Cart();
            cart.Add(id, 42);
            await repo.SaveAsync(cart, Token);
            await repo.SaveAsync(cart, Token);
            cart.Version.Value.ShouldBe(1);
            await provider.GetRequiredService<ISnapshotStore>()
                .StoreAsync(new Snapshot(new StreamId(id.ToString()), cart.Version, "{}"), Token);
            (await repo.GetAsync(id, Token)).Total.ShouldBe(42);
            if (expected == LogLevel.None)
            {
                levels.ShouldBeEmpty();
            }
            else
            {
                levels.ShouldBe(new[] { expected, expected });
            }
        }

        await using var connection = await source.OpenConnectionAsync(Token);
        connection.State.ShouldBe(System.Data.ConnectionState.Open);
    }
}
