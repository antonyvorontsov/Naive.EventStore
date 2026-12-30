using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Naive.EventStore.PostgreSQL;
using Npgsql;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

internal sealed class RoutingFactory(NpgsqlDataSource dataSource) : IEventStoreConnectionFactory
{
    public List<StreamId> Requests { get; } = [];

    public ValueTask<NpgsqlConnection> OpenConnectionAsync(StreamId streamId, CancellationToken cancellationToken)
    {
        Requests.Add(streamId);
        return dataSource.OpenConnectionAsync(cancellationToken);
    }
}
