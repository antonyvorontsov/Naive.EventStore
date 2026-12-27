using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Naive.EventStore;

internal sealed class SnapshotManager<TAggregate, TId>(
    ISnapshotStore store,
    ISnapshotConverter<TAggregate> converter,
    SnapshotPolicy<TAggregate> policy,
    ILogger<SnapshotManager<TAggregate, TId>>? logger = null)
    where TAggregate : Aggregate<TId>
    where TId : notnull
{
    public async Task<TAggregate?> LoadAsync(
        StreamId streamId,
        StreamVersion? target,
        CancellationToken cancellationToken)
    {
        try
        {
            var snapshot = await store.LoadAsync(streamId, cancellationToken);
            if (snapshot == null || snapshot.Version.Value > target?.Value)
            {
                return null;
            }

            var aggregate = converter.Deserialize(snapshot.Data);
            if (aggregate == null)
            {
                return null;
            }

            aggregate.AcceptChanges(snapshot.Version);
            aggregate.SnapshotVersion = snapshot.Version;
            return aggregate;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogFailure(ex, "read", streamId);
            return null;
        }
    }

    public async Task SaveIfDueAsync(StreamId streamId, TAggregate aggregate, CancellationToken cancellationToken)
    {
        if (aggregate.Version.Value - aggregate.SnapshotVersion.Value < policy.Every ||
            cancellationToken.IsCancellationRequested)
        {
            return;
        }

        // The append has already committed. Snapshot failure must not prompt a retry.
        try
        {
            var snapshot = new Snapshot(streamId, aggregate.Version, converter.Serialize(aggregate));
            await store.StoreAsync(snapshot, cancellationToken);
            aggregate.SnapshotVersion = snapshot.Version;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation can skip this optimization after commit.
        }
        catch (Exception ex)
        {
            LogFailure(ex, "write", streamId);
        }
    }

    private void LogFailure(Exception exception, string operation, StreamId streamId)
    {
        if (policy.LogLevel != LogLevel.None)
        {
            logger?.Log(
                policy.LogLevel,
                exception,
                "Snapshot {Operation} failed for stream {StreamId}",
                operation,
                streamId);
        }
    }
}
