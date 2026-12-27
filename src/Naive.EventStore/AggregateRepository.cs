using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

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
        => LoadAsync(mapping.Map(id), null, cancellationToken);

    public async Task<TAggregate> GetAsync(TId id, CancellationToken cancellationToken)
    {
        var streamId = mapping.Map(id);
        return await LoadAsync(streamId, null, cancellationToken)
            ?? throw new AggregateNotFoundException(streamId);
    }

    public async Task<TAggregate> GetAsync(TId id, StreamVersion version, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfZero(version.Value, nameof(version));
        var streamId = mapping.Map(id);
        var aggregate = await LoadAsync(streamId, version, cancellationToken)
            ?? throw new AggregateNotFoundException(streamId);
        if (aggregate.Version != version)
        {
            throw new ArgumentOutOfRangeException(nameof(version), $"Stream '{streamId}' ends at {aggregate.Version}.");
        }

        return aggregate;
    }

    private async Task<TAggregate?> LoadAsync(
        StreamId streamId,
        StreamVersion? target,
        CancellationToken cancellationToken)
    {
        var aggregate = snapshots == null ? null : await snapshots.LoadAsync(streamId, target, cancellationToken);
        if (aggregate != null && target == aggregate.Version)
        {
            return aggregate;
        }

        var from = new StreamVersion(checked((aggregate?.Version.Value ?? 0) + 1));
        var events = target.HasValue
            ? await store.ReadAsync(streamId, from, target.Value, cancellationToken)
            : await store.ReadAsync(streamId, from, cancellationToken);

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

        cancellationToken.ThrowIfCancellationRequested();
        var streamId = mapping.Map(aggregate.Id);
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var enricher in enrichers)
        {
            enricher.Enrich(metadata);
        }

        var events = new EventData[aggregate.Pending.Count];
        for (var i = 0; i < events.Length; i++)
        {
            var pending = aggregate.Pending[i];
            var (name, data) = converter.Serialize(pending);
            events[i] = new EventData(name, data, metadata, pending.OccurredAt);
        }

        var version = await store.AppendAsync(streamId, aggregate.Version, events, cancellationToken);
        aggregate.AcceptChanges(version);
        if (snapshots != null)
        {
            await snapshots.SaveIfDueAsync(streamId, aggregate, cancellationToken);
        }
    }
}
