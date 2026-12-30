using Microsoft.Extensions.Logging;

namespace Naive.EventStore;

internal sealed record SnapshotPolicy<TAggregate>(int Every, LogLevel LogLevel);
