# Stream reads and appends

The **stream version** is the last committed event number, or zero for an empty stream. The **expected version** is the version the writer assumes when appending. Use `StreamId` for stream identifiers and `StreamVersion` for versions, event numbers and read bounds. Keep conversions explicit.

- Accept a nonempty, ordered batch of `EventData`. Create a stream only at expected version zero. Assign consecutive event numbers starting at one and return the committed stream version. A version mismatch rejects the entire batch.
- Keep transaction control in PostgreSQL `AppendAsync`. On one connection and transaction, insert the stream or conditionally advance its version, then insert the batch with `unnest`. Treat a stream write returning no row as a concurrency conflict. Roll back the version change if any event insert fails.
- Read in event number order with inclusive bounds. Buffer the results and release the connection before returning an `IReadOnlyList<StoredEvent>`. Return an empty list for a missing stream.

## ✅ Do

```csharp
await InsertEventsAsync(connection, transaction, streamId, stream, events, cancellationToken);
await transaction.CommitAsync(cancellationToken);
```

## ❌ Avoid

```csharp
await transaction.CommitAsync(cancellationToken);
await InsertEventsAsync(connection, transaction, streamId, stream, events, cancellationToken);
```

Both fragments follow a successful stream version write. Committing early can leave a stream version ahead of its events.
