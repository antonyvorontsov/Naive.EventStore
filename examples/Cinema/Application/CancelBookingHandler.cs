using System.Threading;
using System.Threading.Tasks;
using Cinema.Common;
using Cinema.Domain;
using Naive.EventStore;

namespace Cinema.Application;

internal sealed record CancelBooking(string RequestId);

internal sealed class CancelBookingHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<CancelBooking, Booking>
{
    public async Task<Result<Booking>> HandleAsync(CancelBooking request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(request.RequestId, cancellationToken);
        if (booking == null)
        {
            return Result<Booking>.NotFound("Booking not found.");
        }

        var result = booking.Cancel();
        if (result.IsSuccess)
        {
            await repository.SaveAsync(booking, cancellationToken);
        }

        return result;
    }
}
