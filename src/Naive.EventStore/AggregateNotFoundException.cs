using System;

namespace Naive.EventStore;

public sealed class AggregateNotFoundException(StreamId streamId)
    : Exception($"No aggregate exists for stream '{streamId}'.")
{
    public StreamId StreamId { get; } = streamId;
}
