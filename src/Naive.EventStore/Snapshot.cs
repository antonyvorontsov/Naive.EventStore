namespace Naive.EventStore;

public sealed record Snapshot(StreamId StreamId, StreamVersion Version, string Data);
