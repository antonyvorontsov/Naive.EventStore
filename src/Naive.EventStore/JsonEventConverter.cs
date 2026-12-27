using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Naive.EventStore;

public class JsonEventConverter<TAggregate> : IEventConverter<TAggregate>
{
    private readonly Dictionary<string, Type> _read = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, string> _write = [];
    private JsonSerializerOptions _options = JsonSerializerOptions.Default;

    /// <summary>Registers a stable write name and optional read-only aliases.</summary>
    protected void Register<TEvent>(string name, params string[] aliases) where TEvent : DomainEvent
        => Add<TEvent>(name, aliases);

    internal void Add<TEvent>(string name, string[] aliases) where TEvent : DomainEvent
    {
        ArgumentNullException.ThrowIfNull(aliases);
        if (!_write.TryAdd(typeof(TEvent), name))
        {
            throw new InvalidOperationException($"Event type '{typeof(TEvent)}' is already registered.");
        }

        AddName(name);
        foreach (var alias in aliases)
        {
            AddName(alias);
        }

        void AddName(string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            if (!_read.TryAdd(key, typeof(TEvent)))
            {
                throw new InvalidOperationException(
                    $"Event name '{key}' is already registered for {typeof(TAggregate)}.");
            }
        }
    }

    internal void Configure(JsonSerializerOptions options)
    {
        if (_write.Count == 0)
        {
            throw new InvalidOperationException($"No events registered for {typeof(TAggregate)}.");
        }

        _options = options;
    }

    public (string EventType, string Data) Serialize(DomainEvent @event)
    {
        var type = @event.GetType();
        if (!_write.TryGetValue(type, out var name))
        {
            throw new InvalidOperationException($"Unregistered event type '{type}'.");
        }

        return (name, JsonSerializer.Serialize(@event, type, _options));
    }

    public DomainEvent Deserialize(StoredEvent storedEvent)
    {
        if (!_read.TryGetValue(storedEvent.EventType, out var type))
        {
            throw new InvalidOperationException(
                $"Unknown event name '{storedEvent.EventType}' for {typeof(TAggregate)}.");
        }

        var result = (DomainEvent?)JsonSerializer.Deserialize(storedEvent.Data, type, _options)
            ?? throw new JsonException($"Expected an event of type '{type}'.");
        return result with { OccurredAt = storedEvent.OccurredAt };
    }
}
