using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Naive.EventStore.Configuration;
using Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;
using Naive.EventStore.IntegrationTests.Domains.Carts.Converters;
using Naive.EventStore.IntegrationTests.Domains.Carts.Events;
using Naive.EventStore.IntegrationTests.Domains.Orders.Aggregates;
using Naive.EventStore.IntegrationTests.Domains.Orders.Events;
using Naive.EventStore.IntegrationTests.Infrastructure.Enrichers;
using Naive.EventStore.PostgreSQL;
using Npgsql;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

internal sealed class RepositoryScope : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;

    private RepositoryScope(IServiceCollection services)
    {
        _provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _provider.CreateAsyncScope();
    }

    public static RepositoryScope ForOrders(Database database)
    {
        var services = new ServiceCollection();
        services.AddEventStore(store => store
            .UsePostgreSql(database.ConnectionString)
            .AddAggregate<Order, Guid>(order => order
                .UseStreamId(id => $"order-{id}")
                .AddEvent<OrderCreated>("order-created")));
        return new RepositoryScope(services);
    }

    public static RepositoryScope ForCarts(Database database)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_ => NpgsqlDataSource.Create(database.ConnectionString));
        services.AddEventStore(store => store
            .UsePostgreSql<RoutingFactory>()
            .AddMetadataEnricher<FirstEnricher>()
            .AddMetadataEnricher<SecondEnricher>()
            .AddAggregate<Cart, Guid>(cart => cart
                .UseStreamId(id => $"cart-{id}")
                .UseEventConverter<CartEventConverter>()
                .UseSnapshotting<CartSnapshotConverter>(every: 2)));
        return new RepositoryScope(services);
    }

    public static RepositoryScope ForBrokenCartSnapshots(Database database, List<LogLevel> levels, LogLevel? configured)
    {
        var services = new ServiceCollection();
        services.AddSingleton(levels);
        services.AddSingleton(typeof(ILogger<>), typeof(TestLogger<>));
        services.AddEventStore(store => store
            .UsePostgreSql(database.ConnectionString)
            .AddAggregate<Cart, Guid>(cart => cart
                .UseStreamId(id => id.ToString())
                .AddEvent<ItemAddedToCart>("added")
                .UseSnapshotting<BrokenSnapshotConverter>(
                    1,
                    configured.HasValue ? options => options.LogLevel = configured.Value : null)));
        return new RepositoryScope(services);
    }

    public IAggregateRepository<T, Guid> GetRepository<T>() where T : Aggregate<Guid>, new()
        => Get<IAggregateRepository<T, Guid>>();

    public T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    public TEnricher GetEnricherOfType<TEnricher>() where TEnricher : class, IMetadataEnricher
        => _scope.ServiceProvider.GetServices<IMetadataEnricher>().OfType<TEnricher>().SingleOrDefault()
            ?? throw new InvalidOperationException($"No metadata enricher of type '{typeof(TEnricher)}' is registered.");

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}
