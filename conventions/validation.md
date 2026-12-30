# Validation and guard clauses

- Validate wire formats at the API boundary, business rules in the aggregate and configuration during registration. Keep storage constraints in storage.
- For conflicting configuration options, explain the constraint and how to fix it regardless of registration order.
- Use standard .NET guards for nulls, blank strings and numeric bounds. Avoid repeating a check already guaranteed by a typed input.
- An enum can hold an undefined numeric value. Use the internal `ThrowIfUndefined` extension in configuration code. Preserve the public parameter name when checking a nested setting.
- Use named checks such as `EnsureSnapshotStoreIsRegistered` when registration depends on another service.

## ✅ Do

```csharp
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(every);
var settings = new SnapshotOptions();
options?.Invoke(settings);
settings.LogLevel.ThrowIfUndefined(nameof(options));
```

## ❌ Avoid

```csharp
var settings = new SnapshotOptions();
options?.Invoke(settings);
services.AddSingleton(new SnapshotPolicy<TAggregate>(every, settings.LogLevel));
```

The second example accepts a zero interval and values such as `(LogLevel)999`. Report these errors while the caller is configuring the store.
