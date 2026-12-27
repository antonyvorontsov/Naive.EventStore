using System;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Naive.EventStore;

public sealed class AggregateBuilder<TAggregate, TId>
    where TAggregate : Aggregate<TId>, new()
    where TId : notnull
{
    private Func<TId, string>? _streamId;
    private IEventConverter<TAggregate>? _converter;
    private JsonEventConverter<TAggregate>? _inline;
    private JsonSerializerOptions? _json;
    private Action<IServiceCollection>? _snapshots;

    internal AggregateBuilder() { }

    /// <summary>Maps domain IDs to stable keys unique across all aggregate types.</summary>
    public AggregateBuilder<TAggregate, TId> UseStreamId(Func<TId, string> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (_streamId != null)
        {
            throw new InvalidOperationException("Stream ID mapping is already configured.");
        }

        _streamId = map;
        return this;
    }

    /// <summary>Registers an event inline for a small catalog. Aliases apply only when reading.</summary>
    public AggregateBuilder<TAggregate, TId> AddEvent<TEvent>(string name, params string[] aliases)
        where TEvent : DomainEvent
    {
        if (_converter != null)
        {
            throw new InvalidOperationException("Use either AddEvent or UseEventConverter.");
        }

        _inline ??= new JsonEventConverter<TAggregate>();
        _inline.Add<TEvent>(name, aliases);
        return this;
    }

    /// <summary>Uses a dedicated, thread-safe converter for this aggregate's event catalog.</summary>
    public AggregateBuilder<TAggregate, TId> UseEventConverter<TConverter>()
        where TConverter : class, IEventConverter<TAggregate>, new()
    {
        if (_inline != null || _converter != null)
        {
            throw new InvalidOperationException("Event conversion is already configured.");
        }

        _converter = new TConverter();
        return this;
    }

    /// <summary>Customizes System.Text.Json options for this aggregate's events.</summary>
    public AggregateBuilder<TAggregate, TId> ConfigureJson(Action<JsonSerializerOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(_json ??= new JsonSerializerOptions());
        return this;
    }

    /// <summary>Takes a snapshot after at least the given number of events since the last snapshot.</summary>
    public AggregateBuilder<TAggregate, TId> UseSnapshotting<TConverter>(
        int every,
        Action<SnapshotOptions>? options = null)
        where TConverter : class, ISnapshotConverter<TAggregate>
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(every);
        if (_snapshots != null)
        {
            throw new InvalidOperationException("Snapshotting is already configured.");
        }

        var settings = new SnapshotOptions();
        options?.Invoke(settings);
        if (!Enum.IsDefined(settings.LogLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        _snapshots = services =>
        {
            services.AddSingleton(new SnapshotPolicy<TAggregate>(every, settings.LogLevel));
            services.AddScoped<ISnapshotConverter<TAggregate>, TConverter>();
            services.AddScoped<SnapshotManager<TAggregate, TId>>();
        };
        return this;
    }

    internal void Register(EventStoreBuilder builder)
    {
        var map = _streamId
            ?? throw new InvalidOperationException($"Missing stream ID mapping for {typeof(TAggregate)}.");
        var converter = _converter ?? _inline
            ?? throw new InvalidOperationException($"Missing event converter for {typeof(TAggregate)}.");

        if (converter is JsonEventConverter<TAggregate> json)
        {
            json.Configure(_json ?? JsonSerializerOptions.Default);
        }
        else if (_json != null)
        {
            throw new InvalidOperationException("ConfigureJson requires a JsonEventConverter.");
        }

        var services = builder.Services;
        services.AddSingleton(new StreamMapping<TAggregate, TId>(id => new StreamId(map(id))));
        services.AddSingleton(converter);
        services.AddScoped<IAggregateRepository<TAggregate, TId>, AggregateRepository<TAggregate, TId>>();
        if (_snapshots != null)
        {
            builder.RequiresSnapshots = true;
            _snapshots(services);
        }
    }
}
