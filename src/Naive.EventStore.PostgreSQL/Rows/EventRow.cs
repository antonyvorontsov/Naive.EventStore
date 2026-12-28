using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Naive.EventStore.PostgreSQL.Rows;

internal sealed record EventRow(long Number, string EventType, string Data, string Metadata, DateTime OccurredAt)
{
    public StoredEvent ToStoredEvent(StreamId streamId) => new(
        streamId,
        new StreamVersion(Number),
        EventType,
        Data,
        JsonSerializer.Deserialize<Dictionary<string, string>>(Metadata)
            ?? throw new JsonException("Expected an object for event metadata."),
        OccurredAt);
}
