using System.Threading;
using System.Threading.Tasks;

namespace Naive.EventStore;

public interface IAggregateRepository<TAggregate, in TId>
    where TAggregate : Aggregate<TId>, new()
    where TId : notnull
{
    /// <summary>Checks whether the aggregate has a recorded history.</summary>
    Task<bool> ExistsAsync(TId id, CancellationToken cancellationToken);

    /// <summary>Returns the current state or null if the aggregate does not exist.</summary>
    Task<TAggregate?> FindAsync(TId id, CancellationToken cancellationToken);

    /// <summary>Loads the current state or throws <see cref="AggregateNotFoundException"/>.</summary>
    Task<TAggregate> GetAsync(TId id, CancellationToken cancellationToken);

    /// <summary>Replays through the specified version, inclusive. The version must exist.</summary>
    Task<TAggregate> GetAsync(TId id, StreamVersion version, CancellationToken cancellationToken);

    /// <summary>Appends pending events atomically. An unchanged aggregate requires no storage calls.</summary>
    /// <exception cref="OptimisticConcurrencyException">Another writer changed this stream.</exception>
    Task SaveAsync(TAggregate aggregate, CancellationToken cancellationToken);
}
