using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Common;
using FluentValidation;
using Naive.EventStore;

namespace Cinema.Application;

internal interface IHandler<in TRequest, TResponse> where TResponse : notnull
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

internal sealed class Dispatcher<TRequest, TResponse>(
    IHandler<TRequest, TResponse> handler,
    IEnumerable<IValidator<TRequest>> validators)
    where TResponse : notnull
{
    public async Task<Result<TResponse>> SendAsync(TRequest request, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Result<TResponse>.Invalid(validation.Errors[0].ErrorMessage);
            }
        }

        try
        {
            return await handler.HandleAsync(request, cancellationToken);
        }
        catch (OptimisticConcurrencyException)
        {
            return Result<TResponse>.Conflict("Another request created or changed this booking.");
        }
    }
}
