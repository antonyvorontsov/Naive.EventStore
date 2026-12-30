using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace Naive.EventStore.PostgreSQL;

internal sealed class DefaultConnectionFactory(NpgsqlDataSource dataSource) : IEventStoreConnectionFactory
{
    public ValueTask<NpgsqlConnection> OpenConnectionAsync(StreamId streamId, CancellationToken cancellationToken)
        => dataSource.OpenConnectionAsync(cancellationToken);
}
