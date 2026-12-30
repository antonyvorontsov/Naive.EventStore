namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class StoreSnapshotParameters(Snapshot snapshot)
{
    public string StreamId { get; } = snapshot.StreamId.Value;
    public long Version { get; } = snapshot.Version.Value;
    public string Data { get; } = snapshot.Data;
}
