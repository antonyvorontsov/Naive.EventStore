# PostgreSQL routing and schema

- Pass the stream ID to `OpenConnectionAsync` for custom routing. The default factory uses one data source. The library owns a data source it creates from a connection string. The application retains ownership of a supplied data source. The caller disposes the open connection returned by the factory.
- Keep stream creation time internal to storage. Execute the schema and each partition separately. Use `MonthlyPartition` to compute the inclusive start and exclusive end of each UTC month. Use the original `stream_created_at` returned by the stream write for every event, including appends in later months.
- Preserve the event primary key `(id, stream_created_at)` and uniqueness of `(stream_id, number, stream_created_at)`. Keep stream versions nonnegative and event numbers and snapshot versions positive. The schema uses no foreign keys.
- Treat the `bigserial` event row ID as local to one database. Shards can reuse IDs and transactions can commit out of ID order. Never use row IDs for replay order or as proof that a checkpoint covers all earlier commits.

## ✅ Do

```csharp
var parameters = new InsertEventsParameters(streamId, stream.Version, stream.CreatedAt, events);
```

## ❌ Avoid

```csharp
var parameters = new InsertEventsParameters(streamId, stream.Version, DateTime.UtcNow, events);
```

A stream created in December must still route to its December partition when the next event arrives in January.
