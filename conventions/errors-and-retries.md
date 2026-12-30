# Errors and retries

Represent expected business outcomes with `Result<T>` where the application uses it. Keep invalid configuration, storage failures and version conflicts explicit. Translate errors to HTTP at the API boundary.

Retry only a known recoverable failure. The application decides whether the operation is safe to repeat. In Cinema the dispatcher reruns the handler so it can load fresh state and reapply business rules. It converts the final concurrency failure to a conflict. The library never automatically resubmits a stale batch.

## ✅ Do

```csharp
private const int MaxAttempts = 3;
private const int MinDelayMs = 50;
private const int MaxDelayMs = 200;
```

```csharp
for (var attempt = 1; ; attempt++)
{
    try
    {
        return await handler.HandleAsync(request, cancellationToken);
    }
    catch (OptimisticConcurrencyException) when (attempt < MaxAttempts)
    {
        var delay = Random.Shared.Next(MinDelayMs, MaxDelayMs + 1);
        await Task.Delay(delay, cancellationToken);
    }
}
```

## ❌ Avoid

```csharp
try
{
    await repository.SaveAsync(booking, cancellationToken);
}
catch (Exception)
{
    await repository.SaveAsync(booking, cancellationToken);
}
```

This repeats an unchanged write after arbitrary failures, including cancellation. The three attempts and jitter range above are specific to the Cinema example.
