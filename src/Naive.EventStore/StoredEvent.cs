using System;
using System.Collections.Generic;

namespace Naive.EventStore;

public sealed record StoredEvent(
    StreamId StreamId,
    StreamVersion Number,
    string EventType,
    string Data,
    IReadOnlyDictionary<string, string> Metadata,
    DateTimeOffset OccurredAt);
