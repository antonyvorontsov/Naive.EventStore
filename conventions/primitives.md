# Domain primitives

Use `StreamId` for stream keys and `StreamVersion` for versions, event numbers and read bounds. Keep conversions explicit. Validate values in the constructor and expose meaningful predicates on the type. Use `.Value` at boundaries such as Dapper parameter mapping.

Keep domain types inside the aggregate and follow the [flat event payload convention](events.md#keep-event-payloads-flat) when recording changes.

## ✅ Do

```csharp
public bool IsNew => Value == 0;

public StreamVersion(long value)
{
    ArgumentOutOfRangeException.ThrowIfNegative(value);
    Value = value;
}
```

```csharp
if (expectedVersion.IsNew)
{
    return CreateStreamAsync(connection, transaction, streamId, count, cancellationToken);
}
```

## ❌ Avoid

```csharp
public static implicit operator long(StreamVersion version) => version.Value;
```

```csharp
if (expectedVersion.Value < 0)
{
    throw new ArgumentOutOfRangeException(nameof(expectedVersion));
}
```

Zero represents an empty stream. A stored event number must be positive. The latter constraint belongs to the event storage context.
