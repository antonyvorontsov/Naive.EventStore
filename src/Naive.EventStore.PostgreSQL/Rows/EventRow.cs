using System;

namespace Naive.EventStore.PostgreSQL.Rows;

internal sealed record EventRow(long Number, string EventType, string Data, string Metadata, DateTime OccurredAt);
