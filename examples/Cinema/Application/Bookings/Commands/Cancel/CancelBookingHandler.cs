using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Cinema.Domain.ValueObjects;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Commands.Cancel;

internal sealed class CancelBookingHandler(IAggregateRepository<Booking, BookingId> repository)
    : IHandler<CancelBookingCommand, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(new BookingId(request.RequestId), cancellationToken);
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
            value.Id.Value,
            value.Movie.Value,
            value.Seat.Value,
            value.Status.ToString(),
            value.Version.Value));
    }
}
