using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Naive.EventStore.PostgreSQL.Parameters;

internal sealed class InsertEventsParameters(
    StreamId streamId,
    long version,
    DateTime createdAt,
    IReadOnlyList<EventData> events)
{
    public string StreamId { get; } = streamId.Value;
    public long PreviousVersion { get; } = version - events.Count;
    public DateTime CreatedAt { get; } = createdAt;
    public string[] Names { get; } = events.Select(e => e.EventType).ToArray();
    public string[] Payloads { get; } = events.Select(e => e.Data).ToArray();
    public string[] Metadata { get; } = events.Select(e => JsonSerializer.Serialize(e.Metadata)).ToArray();
    public DateTime[] Times { get; } = events.Select(e => e.OccurredAt.UtcDateTime).ToArray();
}
