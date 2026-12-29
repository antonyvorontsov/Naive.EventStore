# Dapper queries

- Give each query its own `internal sealed` parameter class in `Parameters/`. Convert domain inputs to database values there.
- Define each query result model as a top-level `internal sealed record` with the suffix `Row`. Give it a matching file in `Rows/` and use the provider's `Rows` namespace. Keep scalar results such as `bool` unwrapped.
- Keep row records data-only. The store that reads the rows maps them to the return type and deserializes any JSON fields it needs.
- Use `nameof` for placeholders and result aliases. Bind values with Dapper. Reserve interpolation for identifiers controlled by the code.
- Put each column in long `SELECT`, `INSERT` and `VALUES` lists on a separate line. Keep the column order aligned between the insert and its source.
- Pass the active transaction and cancellation token to each write. The caller controls commit and rollback.

## ✅ Do

```csharp
// Rows/SnapshotRow.cs
namespace Naive.EventStore.PostgreSQL.Rows;

internal sealed record SnapshotRow(long Version, string Data);
```

```csharp
const string sql = $"""
    SELECT number AS {nameof(EventRow.Number)},
           event_type AS {nameof(EventRow.EventType)},
           event_data AS {nameof(EventRow.Data)},
           metadata AS {nameof(EventRow.Metadata)},
           occurred_at AS {nameof(EventRow.OccurredAt)}
    FROM events
    WHERE stream_id = @{nameof(ReadRangeParameters.StreamId)}
      AND number BETWEEN @{nameof(ReadRangeParameters.First)} AND @{nameof(ReadRangeParameters.Last)}
    ORDER BY number
    """;
var command = new CommandDefinition(
    sql,
    new ReadRangeParameters(streamId, from, to),
    cancellationToken: cancellationToken);
```

## ❌ Avoid

```csharp
internal sealed class PostgresSnapshotStore
{
    private sealed record SnapshotRow(long Version, string Data)
    {
        public Snapshot ToSnapshot(StreamId id) => new(id, new StreamVersion(Version), Data);
    }
}
```

```csharp
var sql = $"SELECT number, event_type, event_data FROM events WHERE stream_id = '{streamId.Value}'";
```

Interpolating a stream ID makes the SQL depend on its contents. Parameter binding keeps the query text stable. See [PostgresEventStore](../src/Naive.EventStore.PostgreSQL/PostgresEventStore.cs) for the complete partition-aware query.
