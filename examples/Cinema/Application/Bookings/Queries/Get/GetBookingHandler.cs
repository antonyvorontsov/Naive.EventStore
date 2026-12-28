using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Cinema.Domain.ValueObjects;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Queries.Get;

internal sealed class GetBookingHandler(IAggregateRepository<Booking, BookingId> repository)
    : IHandler<GetBookingQuery, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(GetBookingQuery request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(new BookingId(request.RequestId), cancellationToken);
        if (booking is null)
        {
            return Result<BookingDto>.NotFound("Booking not found.");
        }

        var dto = new BookingDto(
            booking.Id.Value,
            booking.Movie.Value,
            booking.Seat.Value,
            booking.Status.ToString(),
            booking.Version.Value);
        return Result<BookingDto>.Success(dto);
    }
}
