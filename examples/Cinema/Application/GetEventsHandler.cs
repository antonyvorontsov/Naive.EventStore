using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Common;
using Naive.EventStore;

namespace Cinema.Application;

internal sealed record GetEvents(string RequestId);

internal sealed class GetEventsHandler(IEventStore store) : IHandler<GetEvents, IReadOnlyList<StoredEvent>>
{
    public static string StreamKey(string requestId) => $"booking-{requestId}";

    public async Task<Result<IReadOnlyList<StoredEvent>>> HandleAsync(
        GetEvents request,
        CancellationToken cancellationToken)
    {
        var streamId = new StreamId(StreamKey(request.RequestId));
        var events = await store.ReadAsync(streamId, cancellationToken);
        return events.Count == 0
            ? Result<IReadOnlyList<StoredEvent>>.NotFound("Booking not found.")
            : Result<IReadOnlyList<StoredEvent>>.Success(events);
    }
}
