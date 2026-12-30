# Snapshot recovery

A **snapshot** caches aggregate state at a committed stream version. Event history remains authoritative.

- Enable snapshots per aggregate with a converter and a positive event interval. Take a snapshot when the number of events since the previous snapshot reaches or exceeds the interval. Prevent delayed writes from replacing newer snapshots.
- Restore a valid snapshot and replay subsequent events through the end of the stream. Fall back to full replay when no usable snapshot exists. A missing snapshot or a converter returning null needs no error log.
- Once events commit, a snapshot failure must leave the save successful. Reporting failure could cause a caller to retry a committed change. Log snapshot errors at the aggregate's configured level (default `LogLevel.Warning`). Severity affects diagnostics only.

## ✅ Do

```csharp
var version = await store.AppendAsync(streamId, aggregate.Version, events, cancellationToken);
aggregate.AcceptChanges(version);
await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
```

## ❌ Avoid

```csharp
var version = await store.AppendAsync(streamId, aggregate.Version, events, cancellationToken);
await snapshots.SaveIfDueAsync(streamId, aggregate, cancellationToken);
aggregate.AcceptChanges(version);
```

Accept the committed version before evaluating snapshot eligibility. Otherwise the snapshot manager sees the previous version.
