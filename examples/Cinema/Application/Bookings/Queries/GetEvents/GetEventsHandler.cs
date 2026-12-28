using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Application.Common;
using Cinema.Domain.Common;
using Cinema.Domain.ValueObjects;
using Naive.EventStore;

namespace Cinema.Application.Bookings.Queries.GetEvents;

// Diagnostics only. Use the aggregate repository for application decisions.
// Read one ordered stream directly only when you need to inspect individual events and their metadata.
internal sealed class GetEventsHandler(IEventStore store) : IHandler<GetEventsQuery, IReadOnlyList<StoredEvent>>
{
    public static string StreamKey(BookingId id) => $"booking-{id.Value}";

    public async Task<Result<IReadOnlyList<StoredEvent>>> HandleAsync(
        GetEventsQuery request,
        CancellationToken cancellationToken)
    {
        var streamId = new StreamId(StreamKey(new BookingId(request.RequestId)));
        var events = await store.ReadAsync(streamId, cancellationToken);
        return events.Count == 0
            ? Result<IReadOnlyList<StoredEvent>>.NotFound("Booking not found.")
            : Result<IReadOnlyList<StoredEvent>>.Success(events);
    }
}
