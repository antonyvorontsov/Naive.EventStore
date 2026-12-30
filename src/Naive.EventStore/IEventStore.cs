using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Naive.EventStore;

public interface IEventStore
{
    Task<bool> ExistsAsync(StreamId streamId, CancellationToken cancellationToken);

    Task<StreamVersion> AppendAsync(
        StreamId streamId,
        StreamVersion expectedVersion,
        IReadOnlyList<EventData> events,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StoredEvent>> ReadAsync(StreamId streamId, CancellationToken cancellationToken);

    Task<IReadOnlyList<StoredEvent>> ReadAsync(
        StreamId streamId,
        StreamVersion from,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StoredEvent>> ReadAsync(
        StreamId streamId,
        StreamVersion from,
        StreamVersion to,
        CancellationToken cancellationToken);
}
