# Method design

- Put the main operation above its helpers. Read the steps in execution order and keep them at a consistent level of detail.
- Check preconditions early and return immediately when there is no work.
- Let the caller choose between distinct operations, such as creating and updating a stream. Keep each SQL helper focused on one statement.
- Encapsulate a secondary policy, such as snapshot eligibility, behind an intention-revealing method.

## ✅ Do

```csharp
if (aggregate.Pending.Count == 0)
{
    return;
}

var streamId = mapping.Map(aggregate.Id);
var metadata = CollectMetadata();
var events = ConvertEvents(aggregate.Pending, metadata);
var version = await store.AppendAsync(streamId, aggregate.Version, events, cancellationToken);
aggregate.AcceptChanges(version);
await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
```

## ❌ Avoid

```csharp
if (aggregate.Pending.Count > 0)
{
    var metadata = new Dictionary<string, string>();
    foreach (var enricher in enrichers)
    {
        enricher.Enrich(metadata);
    }

    // Serialization, append and snapshot policy all live inside this branch.
}
```

Extract a step when it has a clear responsibility. Keep small, straightforward expressions inline.
