using System.Threading;
using System.Threading.Tasks;

namespace Naive.EventStore;

public interface ISnapshotStore
{
    Task<Snapshot?> LoadAsync(StreamId streamId, CancellationToken cancellationToken);
    Task StoreAsync(Snapshot snapshot, CancellationToken cancellationToken);
}
