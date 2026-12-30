using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Naive.EventStore.Configuration;
using Naive.EventStore.UnitTests.Domains.Carts.Aggregates;
using Naive.EventStore.UnitTests.Domains.Carts.Converters;
using Naive.EventStore.UnitTests.Domains.Carts.Events;
using Naive.EventStore.UnitTests.Infrastructure.Enrichers;
using Shouldly;
using Xunit;

namespace Naive.EventStore.UnitTests;

public sealed class ConfigurationTests
{
    [Fact]
    public void Serialize_EventReadFromAlias_WritesCurrentNameAndPreservesPayload()
    {
        // Arrange
        var converter = new CartConverter();
        var stored = Stored("cart-created-v1", """{"CartId":1,"OccurredAt":"1970-01-01T00:00:00Z"}""");

        // Act
        var @event = converter.Deserialize(stored);
        var (name, data) = converter.Serialize(@event);

        // Assert
        @event.OccurredAt.ShouldBe(DateTimeOffset.UnixEpoch);
        name.ShouldBe("created");
        var payload = JsonSerializer.Deserialize<JsonElement>(data);
        payload.GetProperty("CartId").GetInt32().ShouldBe(1);
        payload.GetProperty("OccurredAt").GetDateTimeOffset().ShouldBe(stored.OccurredAt);
    }

    [Fact]
    public void Deserialize_ConflictingTimestamps_UsesEventJsonOccurrenceTime()
    {
        // Arrange
        var converter = new CartConverter();
        var stored = Stored("created", """{"CartId":1,"OccurredAt":"2026-01-01T00:00:00Z"}""");

        // Act
        var restored = converter.Deserialize(stored);

        // Assert
        restored.OccurredAt.ShouldBe(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Deserialize_UnknownEventName_ThrowsInvalidOperationException()
    {
        // Arrange
        var converter = new CartConverter();

        // Act
        var error = Record.Exception(() => converter.Deserialize(Stored("unknown", "{}")));

        // Assert
        error.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Serialize_UnregisteredEvent_ThrowsInvalidOperationException()
    {
        // Arrange
        var converter = new CartConverter();

        // Act
        var error = Record.Exception(() => converter.Serialize(new CartDeleted(1)));

        // Assert
        error.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ConfigureJson_CustomNaming_OnlyAffectsConfiguredConverter()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(_ => throw new InvalidOperationException());
        services.AddEventStore(b => b.AddAggregate<Cart, int>(a => a
            .UseStreamId(id => $"cart-{id}")
            .ConfigureJson(o => o.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower)
            .AddEvent<CartCreated>("created")));
        using var provider = services.BuildServiceProvider();
        var converter = provider.GetRequiredService<IEventConverter<Cart>>();
        var created = new CartCreated(1) { OccurredAt = DateTimeOffset.UnixEpoch };

        // Act
        var (_, data) = converter.Serialize(created);
        var defaultData = new CartConverter().Serialize(created).Data;

        // Assert
        var payload = JsonSerializer.Deserialize<JsonElement>(data);
        payload.GetProperty("cart_id").GetInt32().ShouldBe(1);
        payload.GetProperty("occurred_at").GetDateTimeOffset().ShouldBe(created.OccurredAt);
        converter.Deserialize(Stored("created", data)).ShouldBeOfType<CartCreated>().CartId.ShouldBe(1);
        var defaultPayload = JsonSerializer.Deserialize<JsonElement>(defaultData);
        defaultPayload.GetProperty("CartId").GetInt32().ShouldBe(1);
        defaultPayload.GetProperty("OccurredAt").GetDateTimeOffset().ShouldBe(created.OccurredAt);
    }

    [Fact]
    public void AddAggregate_InvalidConfiguration_ReportsRegistrationError()
    {
        // Arrange
        const string conversionConflict =
            "Register one converter with UseEventConverter or register all events inline with AddEvent.";
        (Action<AggregateConfigurationBuilder<Cart, int>> Configure, string Message)[] cases =
        [
            (a => a.AddEvent<CartCreated>("created"), "stream Id"),
            (a => a.UseStreamId(id => id.ToString()), "converter"),
            (a => a.AddEvent<CartCreated>("created").AddEvent<CartDeleted>("created"), "already registered"),
            (a => a.AddEvent<CartCreated>("created", "alias", "alias"), "already registered"),
            (a => a.AddEvent<CartCreated>("created").AddEvent<CartCreated>("other"), "already registered"),
            (a => a.UseEventConverter<CartConverter>().AddEvent<CartCreated>("x"), conversionConflict),
            (a => a.AddEvent<CartCreated>("x").UseEventConverter<CartConverter>(), conversionConflict),
            (a => a.UseEventConverter<CartConverter>().UseEventConverter<CartConverter>(), conversionConflict),
        ];

        foreach (var (configure, message) in cases)
        {
            var services = new ServiceCollection();

            // Act
            var error = Record.Exception(() => services.AddEventStore(b => b.AddAggregate<Cart, int>(configure)));

            // Assert
            error.ShouldBeOfType<InvalidOperationException>().Message.ShouldContain(message);
        }
    }

    [Fact]
    public void AddEventStore_SnapshottingWithoutSnapshotStore_RejectsRegistration()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(_ => throw new InvalidOperationException());

        // Act
        var error = Record.Exception(() => services.AddEventStore(b => b.AddAggregate<Cart, int>(a => a
            .UseStreamId(id => id.ToString())
            .UseEventConverter<CartConverter>()
            .UseSnapshotting<Snapshots>(1))));

        // Assert
        error.ShouldBeOfType<InvalidOperationException>().Message.ShouldContain(nameof(ISnapshotStore));
    }

    [Fact]
    public void AddEventStore_MissingProvider_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var error = Record.Exception(() => services.AddEventStore(_ => { }));

        // Assert
        error.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void AddMetadataEnricher_MultipleRegistrations_PreservesOrderAndLifetimes()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(_ => throw new InvalidOperationException());

        // Act
        services.AddEventStore(b => b.AddMetadataEnricher<Enricher>()
            .AddMetadataEnricher<Enricher>(ServiceLifetime.Singleton)
            .AddMetadataEnricher<Enricher>(ServiceLifetime.Transient));

        // Assert
        services.Where(d => d.ServiceType == typeof(IMetadataEnricher)).Select(d => d.Lifetime)
            .ShouldBe(new[] { ServiceLifetime.Scoped, ServiceLifetime.Singleton, ServiceLifetime.Transient });
    }

    [Fact]
    public void AddMetadataEnricher_UndefinedLifetime_RejectsRegistration()
    {
        // Arrange
        var services = new ServiceCollection();
        var lifetime = (ServiceLifetime)999;

        // Act
        var error = Record.Exception(() => services.AddEventStore(b => b.AddMetadataEnricher<Enricher>(lifetime)));

        // Assert
        error.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("lifetime");
    }

    [Fact]
    public void UseSnapshotting_UndefinedLogLevel_RejectsRegistration()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var error = Record.Exception(() => services.AddEventStore(b => b.AddAggregate<Cart, int>(a =>
            a.UseSnapshotting<Snapshots>(1, options => options.LogLevel = (LogLevel)999))));

        // Assert
        error.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("options");
    }

    [Fact]
    public void StreamId_BlankValue_ThrowsArgumentException()
    {
        // Arrange
        const string value = "  ";

        // Act
        var error = Record.Exception(() => new StreamId(value));

        // Assert
        error.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void StreamVersion_NegativeValue_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const long value = -1;

        // Act
        var error = Record.Exception(() => new StreamVersion(value));

        // Assert
        error.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void IsNew_ExpectedVersion_ReturnsTrueOnlyForZero(long value, bool expected)
    {
        // Arrange
        var version = new StreamVersion(value);

        // Act
        var isNew = version.IsNew;

        // Assert
        isNew.ShouldBe(expected);
        (version == StreamVersion.Zero).ShouldBe(expected);
    }

    private static StoredEvent Stored(string name, string data) =>
        new(
            new StreamId("cart-1"),
            new StreamVersion(1),
            name,
            data,
            new Dictionary<string, string>(),
            DateTimeOffset.UnixEpoch);
}
