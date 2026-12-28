using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Cinema.Domain.ValueObjects;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Commands.Book;

internal sealed class BookSeatHandler(IAggregateRepository<Booking, BookingId> repository)
    : IHandler<BookSeatCommand, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(BookSeatCommand request, CancellationToken cancellationToken)
    {
        var booking = new Booking();
        var result = booking.Book(
            new BookingId(request.RequestId),
            new Movie(request.Movie),
            new Seat(request.Seat));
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
