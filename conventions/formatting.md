# C# formatting

- Use UTF-8, LF, four spaces, a final newline and no trailing whitespace. Use two spaces for project, solution, JSON and YAML files. Make recipes require tabs.
- Use explicit per-file imports outside a file-scoped namespace, with System imports first.
- Always use braces for control flow. Prefer `is null` and `is not null` for reference checks. Check the intended semantics when a type overloads equality.
- Name literal null arguments when the meaning would otherwise be unclear.
- Keep short signatures and calls on one line. At 120 columns, wrap immediately after the opening parenthesis and indent each argument or parameter on its own line. Apply this to primary constructors too.

## ✅ Do

```csharp
if (booking is null)
{
    return Result<BookingDto>.NotFound("Booking not found.");
}

return ReadRangeAsync(streamId, from, to: null, cancellationToken);
```

```csharp
var stream = await UpdateStreamAsync(
    connection,
    transaction,
    streamId,
    expectedVersion,
    events.Count,
    cancellationToken);
```

## ❌ Avoid

```csharp
if (booking == null)
    return Result<BookingDto>.NotFound("Booking not found.");

return ReadRangeAsync(streamId, from, null, cancellationToken);
```

```csharp
var stream = await UpdateStreamAsync(connection, transaction,
    streamId, expectedVersion, events.Count, cancellationToken);
```

See [tooling](tooling.md) for the distinction between automated checks and review.
