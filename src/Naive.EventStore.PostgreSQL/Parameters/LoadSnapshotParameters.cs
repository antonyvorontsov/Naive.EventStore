namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class LoadSnapshotParameters(StreamId streamId)
{
    public string StreamId { get; } = streamId.Value;
}
