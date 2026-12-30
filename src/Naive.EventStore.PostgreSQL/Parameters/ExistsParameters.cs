namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class ExistsParameters(StreamId streamId)
{
    public string StreamId { get; } = streamId.Value;
}
