# Async operations and cancellation

Require an explicit `CancellationToken` as the final parameter of asynchronous operations you control. Forward it through repositories, database commands, retries and delays. Keep framework-mandated signatures such as `DisposeAsync()`.

Pass the token to snapshot and event reads. Once the events are buffered, replay the batch without checking cancellation between events. Avoid redundant checks immediately before a call that already honors the token. Cancellation after a successful commit may skip snapshot work without failing the save.

## ✅ Do

```csharp
var command = new CommandDefinition(
    sql,
    new ExistsParameters(streamId),
    cancellationToken: cancellationToken);
await using var connection = await factory.OpenConnectionAsync(streamId, cancellationToken);
return await connection.QuerySingleAsync<bool>(command);
```

## ❌ Avoid

```csharp
await using var connection = await factory.OpenConnectionAsync(streamId, CancellationToken.None);
return await connection.QuerySingleAsync<bool>(sql, new ExistsParameters(streamId));
```

A caller that cancels this request could still wait for both the connection and the query.
