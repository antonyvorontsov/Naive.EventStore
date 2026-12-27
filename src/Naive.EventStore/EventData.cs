using System;
using System.Collections.Generic;

namespace Naive.EventStore;

public sealed record EventData(
    string EventType,
    string Data,
    IReadOnlyDictionary<string, string> Metadata,
    DateTimeOffset OccurredAt);
