using System;
using System.Threading.Tasks;
using Dapper;
using Naive.EventStore.PostgreSQL.Migrations;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

public sealed class Database : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();
    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await connection.ExecuteAsync(Sql.PartitionedEventStore);
        var now = DateTime.UtcNow;
        foreach (var date in new[] { now.AddMonths(-1), now, now.AddMonths(1) })
        {
            await connection.ExecuteAsync(Sql.CreateMonthlyPartition(date.Year, date.Month));
        }
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
