using System;
using System.Collections.Generic;

namespace Naive.EventStore;

public abstract class Aggregate<TId> where TId : notnull
{
    private readonly List<DomainEvent> _pending = [];

    public TId Id { get; protected set; } = default!;
    public StreamVersion Version { get; private set; }

    internal IReadOnlyList<DomainEvent> Pending => _pending;
    internal StreamVersion SnapshotVersion { get; set; }

    /// <summary>Updates the state for a new event and records it for the next save.</summary>
    protected void Apply(DomainEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        When(@event);
        _pending.Add(@event);
    }

    /// <summary>Updates the state for both new and replayed events without raising further events.</summary>
    protected abstract void When(DomainEvent @event);

    internal void Replay(DomainEvent @event, StreamVersion version)
    {
        When(@event);
        Version = version;
    }

    internal void AcceptChanges(StreamVersion version)
    {
        Version = version;
        _pending.Clear();
    }
}
