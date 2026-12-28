using System;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Domain.Common;
using Naive.EventStore;

namespace Cinema.Application.Common;

// We wrote this simple dispatcher to demonstrate request handling in the example
// without adding a dependency on MediatR or Mediator.
internal sealed class Dispatcher<TRequest, TResponse>(IHandler<TRequest, TResponse> handler)
    where TResponse : notnull
{
    private const int MaxAttempts = 3;
    private const int MinDelayMs = 50;
    private const int MaxDelayMs = 200;

    public async Task<Result<TResponse>> SendAsync(TRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await HandleWithRetryAsync(request, cancellationToken);
        }
        catch (OptimisticConcurrencyException)
        {
            return Result<TResponse>.Conflict("Another request created or changed this booking.");
        }
    }

    private async Task<Result<TResponse>> HandleWithRetryAsync(TRequest request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // Run the entire handler again so it can reload state and recheck the booking rules.
                return await handler.HandleAsync(request, cancellationToken);
            }
            catch (OptimisticConcurrencyException) when (attempt < MaxAttempts)
            {
                var delay = Random.Shared.Next(MinDelayMs, MaxDelayMs + 1);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
