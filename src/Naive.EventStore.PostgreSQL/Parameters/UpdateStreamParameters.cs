namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class UpdateStreamParameters(StreamId streamId, StreamVersion expectedVersion, int count)
{
    public string StreamId { get; } = streamId.Value;
    public long ExpectedVersion { get; } = expectedVersion.Value;
    public long Version { get; } = checked(expectedVersion.Value + count);
}
