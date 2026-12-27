# Comments and public documentation

Write code, comments, exceptions, tests and documentation in English. Explain decisions whose consequences are easy to miss. Document public methods and extension points first.

Use `summary` for the operation, `remarks` for special behavior, `param` and `returns` for contract details and `exception` for failure conditions. Keep XML references valid when renaming types.

## ✅ Do

```csharp
/// <summary>Restores aggregate state from a stored snapshot.</summary>
/// <remarks>Return <see langword="null"/> to replay the stream when the snapshot is unusable.</remarks>
TAggregate? Deserialize(string data);
```

```csharp
// A failed snapshot must never trigger a retry of an already committed append.
await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
```

## ❌ Avoid

```csharp
/// <summary>Returns null sometimes.</summary>
TAggregate? Deserialize(string data);

// Save snapshot if needed.
await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
```
