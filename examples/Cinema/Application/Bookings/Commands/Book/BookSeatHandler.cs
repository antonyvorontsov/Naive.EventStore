using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain;
using Cinema.Domain.Common;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Commands.Book;

internal sealed class BookSeatHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<BookSeatCommand, BookingDto>
{
    public async Task<Result<BookingDto>> HandleAsync(BookSeatCommand request, CancellationToken cancellationToken)
    {
        var booking = new Booking();
        var result = booking.Book(request.RequestId, request.Movie, request.Seat);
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
