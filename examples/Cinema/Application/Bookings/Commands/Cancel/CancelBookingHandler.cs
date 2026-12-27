using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Commands.Cancel;

internal sealed class CancelBookingHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<CancelBookingCommand, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(request.RequestId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDto>.NotFound("Booking not found.");
        }

        var result = booking.Cancel();
        if (result.IsSuccess)
        {
            await repository.SaveAsync(booking, cancellationToken);
        }

        return result.Map(value => new BookingDto(
            value.Id,
            value.Movie,
            value.Seat,
            value.Status.ToString(),
            value.Version.Value));
    }
}
