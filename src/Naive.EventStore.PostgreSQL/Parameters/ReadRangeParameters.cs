namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class ReadRangeParameters(StreamId streamId, StreamVersion from, StreamVersion? to)
{
    public string StreamId { get; } = streamId.Value;
    public long First { get; } = from.Value;
    public long Last { get; } = to?.Value ?? long.MaxValue;
}
