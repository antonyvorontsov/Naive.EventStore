using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Queries.Get;

internal sealed class GetBookingHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<GetBookingQuery, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(GetBookingQuery request, CancellationToken cancellationToken)
    {
        var booking = await repository.FindAsync(request.RequestId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDto>.NotFound("Booking not found.");
        }

        var dto = new BookingDto(
            booking.Id,
            booking.Movie,
            booking.Seat,
            booking.Status.ToString(),
            booking.Version.Value);
        return Result<BookingDto>.Success(dto);
    }
}
