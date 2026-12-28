# Aggregate lifecycle and repository behavior

An **aggregate** enforces business rules as a unit. Its **stream** is the ordered history of events that describe changes to that aggregate. Use these terms consistently in public APIs, tests and documentation.

- Let applications keep their domain identifier types. Require an explicit `UseStreamId` mapping per aggregate. Keep it stable across CLR renames and distinct across aggregates that share a local ID, such as `order-42` and `customer-42`.
- For a new domain event, `Apply` calls `When` to update state and records the event as pending. Keep pending events until the append succeeds. The aggregate's `Version` reflects only committed events. Skip storage when saving an unchanged aggregate.
- Change domain state only in `When` or its `On` handlers, including in test aggregates. Prepare tests through domain operations or replay. Reserve direct state hydration for snapshot converters and make that purpose explicit with a name such as `RestoreSnapshot`.
- For full replay, create an empty aggregate through its public parameterless constructor. The first event establishes initial state. Call `When` directly in event number order so replay never creates pending events. Leave event dispatch inside `When` to the application.
- For a missing aggregate, `FindAsync` returns null and `GetAsync` throws `AggregateNotFoundException`. Both methods load the current state.

## ✅ Do

```csharp
aggregate.Replay(converter.Deserialize(stored), stored.Number);
```

## ❌ Avoid

```csharp
Apply(converter.Deserialize(stored));
```

Replay updates state without queuing a duplicate event. The second call would append history again on the next save.
