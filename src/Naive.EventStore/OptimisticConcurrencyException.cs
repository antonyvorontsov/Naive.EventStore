using System;

namespace Naive.EventStore;

public sealed class OptimisticConcurrencyException(StreamId streamId, StreamVersion expectedVersion)
    : Exception($"Stream '{streamId}' does not match expected version {expectedVersion}.")
{
    public StreamId StreamId { get; } = streamId;
    public StreamVersion ExpectedVersion { get; } = expectedVersion;
}
