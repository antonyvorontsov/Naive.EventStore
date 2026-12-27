using System.Threading;
using System.Threading.Tasks;
using Cinema.Domain.Common;

namespace Cinema.Application.Common;

internal interface IHandler<in TRequest, TResponse> where TResponse : notnull
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
