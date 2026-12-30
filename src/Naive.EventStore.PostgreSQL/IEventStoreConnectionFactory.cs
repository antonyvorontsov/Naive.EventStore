using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace Naive.EventStore.PostgreSQL;

public interface IEventStoreConnectionFactory
{
    /// <summary>
    /// Opens a connection owned by the caller. Custom factories may route by stream Id.
    /// The default factory ignores the stream Id and uses a single data source.
    /// </summary>
    ValueTask<NpgsqlConnection> OpenConnectionAsync(StreamId streamId, CancellationToken cancellationToken);
}
