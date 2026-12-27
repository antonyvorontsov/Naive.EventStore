using System;
using System.Text.Json.Serialization;

namespace Naive.EventStore;

public abstract record DomainEvent
{
    [JsonIgnore]
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}
