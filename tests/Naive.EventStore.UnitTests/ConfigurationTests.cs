using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Naive.EventStore.UnitTests;

public sealed class ConfigurationTests
{
    private sealed class Cart : Aggregate<int>
    {
        protected override void When(DomainEvent @event) => Id = ((Created)@event).CartId;
    }

    private sealed record Created(int CartId) : DomainEvent;
    private sealed record Deleted : DomainEvent;

    private sealed class CartConverter : JsonEventConverter<Cart>
    {
        public CartConverter() => Register<Created>("created", "cart-created-v1");
    }

    private sealed class Enricher : IMetadataEnricher
    {
        public void Enrich(IDictionary<string, string> metadata) => metadata["key"] = "value";
    }

    private static StoredEvent Stored(string name, string data) =>
        new(
            new StreamId("cart-1"),
            new StreamVersion(1),
            name,
            data,
            new Dictionary<string, string>(),
            DateTimeOffset.UnixEpoch);

    [Fact]
    public void ConverterReadsAliasesAndWritesOnlyTheCurrentName()
    {
        var converter = new CartConverter();
        var @event = converter.Deserialize(Stored("cart-created-v1", """{"CartId":1}"""));
        @event.OccurredAt.ShouldBe(DateTimeOffset.UnixEpoch);
        var (name, data) = converter.Serialize(@event);
        name.ShouldBe("created");
        data.ShouldBe("""{"CartId":1}""");
    }

    [Fact]
    public void UnknownEventsAreRejected()
    {
        var converter = new CartConverter();
        Should.Throw<InvalidOperationException>(() => converter.Deserialize(Stored("unknown", "{}")));
        Should.Throw<InvalidOperationException>(() => converter.Serialize(new Deleted()));
    }

    [Fact]
    public void CustomNamingOnlyAffectsTheConfiguredConverter()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(_ => throw new InvalidOperationException());
        services.AddEventStore(b => b.AddAggregate<Cart, int>(a => a
            .UseStreamId(id => $"cart-{id}")
            .ConfigureJson(o => o.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower)
            .AddEvent<Created>("created")));
        using var provider = services.BuildServiceProvider();
        var converter = provider.GetRequiredService<IEventConverter<Cart>>();
        var (_, data) = converter.Serialize(new Created(1));
        data.ShouldBe("""{"cart_id":1}""");
        converter.Deserialize(Stored("created", data)).ShouldBeOfType<Created>().CartId.ShouldBe(1);
        new CartConverter().Serialize(new Created(1)).Data.ShouldBe("""{"CartId":1}""");
    }

    [Fact]
    public void InvalidConfigurationFailsBeforeResolvingAnyServices()
    {
        static void Invalid(Action<AggregateBuilder<Cart, int>> configure, string message)
        {
            var services = new ServiceCollection();
            Should.Throw<InvalidOperationException>(() => services.AddEventStore(
                b => b.AddAggregate<Cart, int>(configure))).Message.ShouldContain(message);
        }

        Invalid(a => a.AddEvent<Created>("created"), "stream ID");
        Invalid(a => a.UseStreamId(id => id.ToString()), "converter");
        Invalid(a => a.AddEvent<Created>("created").AddEvent<Deleted>("created"), "already registered");
        Invalid(a => a.AddEvent<Created>("created", "alias", "alias"), "already registered");
        Invalid(a => a.AddEvent<Created>("created").AddEvent<Created>("other"), "already registered");
        Invalid(a => a.UseEventConverter<CartConverter>().AddEvent<Created>("x"), "AddEvent");
        Invalid(a => a.AddEvent<Created>("x").UseEventConverter<CartConverter>(), "already configured");
        Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddEventStore(_ => { }));
    }

    [Fact]
    public void EnricherLifetimesAreExplicitAndOrdered()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(_ => throw new InvalidOperationException());
        services.AddEventStore(b => b.AddMetadataEnricher<Enricher>()
            .AddMetadataEnricher<Enricher>(ServiceLifetime.Singleton)
            .AddMetadataEnricher<Enricher>(ServiceLifetime.Transient));

        services.Where(d => d.ServiceType == typeof(IMetadataEnricher)).Select(d => d.Lifetime)
            .ShouldBe(new[] { ServiceLifetime.Scoped, ServiceLifetime.Singleton, ServiceLifetime.Transient });
    }

    [Fact]
    public void StreamIdentifiersAndVersionsRejectInvalidValues()
    {
        Should.Throw<ArgumentException>(() => new StreamId("  "));
        Should.Throw<ArgumentOutOfRangeException>(() => new StreamVersion(-1));
        new StreamVersion(0).ShouldBe(StreamVersion.Zero);
    }
}
