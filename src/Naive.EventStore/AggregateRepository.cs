using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Naive.EventStore.Configuration;

namespace Naive.EventStore;

internal sealed class AggregateRepository<TAggregate, TId>(
    IEventStore store,
    StreamMapping<TAggregate, TId> mapping,
    IEventConverter<TAggregate> converter,
    IEnumerable<IMetadataEnricher> enrichers,
    SnapshotManager<TAggregate, TId>? snapshots = null)
    : IAggregateRepository<TAggregate, TId>
    where TAggregate : Aggregate<TId>, new()
    where TId : notnull
{
    public Task<bool> ExistsAsync(TId id, CancellationToken cancellationToken)
        => store.ExistsAsync(mapping.Map(id), cancellationToken);

    public Task<TAggregate?> FindAsync(TId id, CancellationToken cancellationToken)
        => LoadAsync(mapping.Map(id), cancellationToken);

    public async Task<TAggregate> GetAsync(TId id, CancellationToken cancellationToken)
    {
        var streamId = mapping.Map(id);
        return await LoadAsync(streamId, cancellationToken)
            ?? throw new AggregateNotFoundException(streamId);
    }

    private async Task<TAggregate?> LoadAsync(StreamId streamId, CancellationToken cancellationToken)
    {
        var aggregate = snapshots is null ? null : await snapshots.LoadAsync(streamId, cancellationToken);
        var from = new StreamVersion(checked((aggregate?.Version.Value ?? 0) + 1));
        var events = await store.ReadAsync(streamId, from, cancellationToken);

        if (events.Count == 0)
        {
            return aggregate;
        }

        aggregate ??= new TAggregate();
        foreach (var stored in events)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (stored.Number.Value != aggregate.Version.Value + 1)
            {
                throw new InvalidOperationException($"Unexpected event number {stored.Number} in stream '{streamId}'.");
            }

            aggregate.Replay(converter.Deserialize(stored), stored.Number);
        }

        return aggregate;
    }

    public async Task SaveAsync(TAggregate aggregate, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        if (aggregate.Pending.Count == 0)
        {
            return;
        }

        var streamId = mapping.Map(aggregate.Id);
        var metadata = CollectMetadata();
        var events = ConvertEvents(aggregate.Pending, metadata);
        var version = await store.AppendAsync(streamId, aggregate.Version, events, cancellationToken);
        aggregate.AcceptChanges(version);
        await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
    }

    private IReadOnlyDictionary<string, string> CollectMetadata()
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var enricher in enrichers)
        {
            enricher.Enrich(metadata);
        }

        return metadata;
    }

    private EventData[] ConvertEvents(
        IReadOnlyList<DomainEvent> pendingEvents,
        IReadOnlyDictionary<string, string> metadata)
    {
        var events = new EventData[pendingEvents.Count];
        for (var i = 0; i < events.Length; i++)
        {
            var pending = pendingEvents[i];
            var (name, data) = converter.Serialize(pending);
            events[i] = new EventData(name, data, metadata, pending.OccurredAt);
        }

        return events;
    }

    private async Task SaveSnapshotIfNeededAsync(
        StreamId streamId,
        TAggregate aggregate,
        CancellationToken cancellationToken)
    {
        if (snapshots is not null)
        {
            await snapshots.SaveIfDueAsync(streamId, aggregate, cancellationToken);
        }
    }
}
