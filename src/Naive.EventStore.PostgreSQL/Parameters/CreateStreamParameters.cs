namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class CreateStreamParameters(StreamId streamId, int count)
{
    public string StreamId { get; } = streamId.Value;
    public long Version { get; } = count;
}
