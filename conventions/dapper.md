# Dapper queries

- Give each query its own `internal sealed` parameter class in `Parameters/`. Convert domain inputs to database values there.
- Use `nameof` for placeholders and result aliases. Bind values with Dapper. Reserve interpolation for identifiers controlled by the code.
- Put each column in long `SELECT`, `INSERT` and `VALUES` lists on a separate line. Keep the column order aligned between the insert and its source.
- Pass the active transaction and cancellation token to each write. The caller controls commit and rollback.

## ✅ Do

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
var sql = $"SELECT number, event_type, event_data FROM events WHERE stream_id = '{streamId.Value}'";
```

Interpolating a stream ID makes the SQL depend on its contents. Parameter binding keeps the query text stable. See [PostgresEventStore](../src/Naive.EventStore.PostgreSQL/PostgresEventStore.cs) for the complete partition-aware query.
