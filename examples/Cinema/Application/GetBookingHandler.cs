using System.Threading;
using System.Threading.Tasks;
using Cinema.Common;
using Cinema.Domain;
using Naive.EventStore;

namespace Cinema.Application;

internal sealed record GetBooking(string RequestId);

internal sealed class GetBookingHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<GetBooking, Booking>
{
    public async Task<Result<Booking>> HandleAsync(GetBooking request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(request.RequestId, cancellationToken);
        return booking == null
            ? Result<Booking>.NotFound("Booking not found.")
            : Result<Booking>.Success(booking);
    }
}
