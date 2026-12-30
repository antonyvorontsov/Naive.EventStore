using System;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Naive.EventStore.Configuration;

public sealed class AggregateConfigurationBuilder<TAggregate, TId>
    where TAggregate : Aggregate<TId>, new()
    where TId : notnull
{
    private const string EventConversionConflict =
        "Each aggregate requires exactly one event conversion strategy. " +
        "Register one converter with UseEventConverter or register all events inline with AddEvent.";

    private Func<TId, string>? _mapStreamId;
    private IEventConverter<TAggregate>? _dedicatedEventConverter;
    private JsonEventConverter<TAggregate>? _inlineEventConverter;
    private JsonSerializerOptions? _jsonSerializerOptions;
    private Action<IServiceCollection>? _registerSnapshotServices;

    internal AggregateConfigurationBuilder() { }

    /// <summary>Maps domain Ids to stable keys unique across all aggregate types.</summary>
    public AggregateConfigurationBuilder<TAggregate, TId> UseStreamId(Func<TId, string> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (_mapStreamId is not null)
        {
            throw new InvalidOperationException("Stream Id mapping is already configured.");
        }

        _mapStreamId = map;
        return this;
    }

    /// <summary>Registers an event inline for a small catalog. Aliases apply only when reading.</summary>
    public AggregateConfigurationBuilder<TAggregate, TId> AddEvent<TEvent>(string name, params string[] aliases)
        where TEvent : DomainEvent
    {
        if (_dedicatedEventConverter is not null)
        {
            throw new InvalidOperationException(EventConversionConflict);
        }

        _inlineEventConverter ??= new JsonEventConverter<TAggregate>();
        _inlineEventConverter.Add<TEvent>(name, aliases);
        return this;
    }

    /// <summary>Uses a dedicated, thread-safe converter for this aggregate's event catalog.</summary>
    public AggregateConfigurationBuilder<TAggregate, TId> UseEventConverter<TConverter>()
        where TConverter : class, IEventConverter<TAggregate>, new()
    {
        if (_inlineEventConverter is not null || _dedicatedEventConverter is not null)
        {
            throw new InvalidOperationException(EventConversionConflict);
        }

        _dedicatedEventConverter = new TConverter();
        return this;
    }

    /// <summary>Customizes System.Text.Json options for this aggregate's events.</summary>
    public AggregateConfigurationBuilder<TAggregate, TId> ConfigureJson(Action<JsonSerializerOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(_jsonSerializerOptions ??= new JsonSerializerOptions());
        return this;
    }

    /// <summary>Takes a snapshot after at least the given number of events since the last snapshot.</summary>
    public AggregateConfigurationBuilder<TAggregate, TId> UseSnapshotting<TConverter>(
        int every,
        Action<SnapshotOptions>? options = null)
        where TConverter : class, ISnapshotConverter<TAggregate>
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(every);
        if (_registerSnapshotServices is not null)
        {
            throw new InvalidOperationException("Snapshotting is already configured.");
        }

        var settings = new SnapshotOptions();
        options?.Invoke(settings);
        settings.LogLevel.ThrowIfUndefined(nameof(options));

        _registerSnapshotServices = services =>
        {
            services.AddSingleton(new SnapshotPolicy<TAggregate>(every, settings.LogLevel));
            services.AddScoped<ISnapshotConverter<TAggregate>, TConverter>();
            services.AddScoped<SnapshotManager<TAggregate, TId>>();
        };
        return this;
    }

    internal void Register(EventStoreBuilder builder)
    {
        var map = _mapStreamId
            ?? throw new InvalidOperationException($"Missing stream Id mapping for {typeof(TAggregate)}.");
        var converter = _dedicatedEventConverter ?? _inlineEventConverter
            ?? throw new InvalidOperationException($"Missing event converter for {typeof(TAggregate)}.");

        if (converter is JsonEventConverter<TAggregate> json)
        {
            json.Configure(_jsonSerializerOptions ?? JsonSerializerOptions.Default);
        }
        else if (_jsonSerializerOptions is not null)
        {
            throw new InvalidOperationException("ConfigureJson requires a JsonEventConverter.");
        }

        var services = builder.Services;
        services.AddSingleton(new StreamMapping<TAggregate, TId>(id => new StreamId(map(id))));
        services.AddSingleton(converter);
        services.AddScoped<IAggregateRepository<TAggregate, TId>, AggregateRepository<TAggregate, TId>>();
        if (_registerSnapshotServices is not null)
        {
            builder.RequiresSnapshots = true;
            _registerSnapshotServices(services);
        }
    }
}
