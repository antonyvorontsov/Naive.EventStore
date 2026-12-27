using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace Naive.EventStore.PostgreSQL;

public interface IEventStoreConnectionFactory
{
    /// <summary>
    /// Opens a connection owned by the caller. Custom factories may route by stream ID.
    /// The default factory ignores the stream ID and uses a single data source.
    /// </summary>
    ValueTask<NpgsqlConnection> OpenConnectionAsync(StreamId streamId, CancellationToken cancellationToken);
}
