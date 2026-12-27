using System.Threading;
using System.Threading.Tasks;
using Cinema.Common;
using Cinema.Domain;
using Naive.EventStore;

namespace Cinema.Application;

internal sealed record BookSeat(string RequestId, string Movie, string Seat);

internal sealed class BookSeatHandler(IAggregateRepository<Booking, string> repository)
    : IHandler<BookSeat, Booking>
{
    public async Task<Result<Booking>> HandleAsync(BookSeat request, CancellationToken cancellationToken)
    {
        var booking = new Booking();
        var result = booking.Book(request.RequestId, request.Movie, request.Seat);
        if (result.IsSuccess)
        {
            await repository.SaveAsync(booking, cancellationToken);
        }

        return result;
    }
}
