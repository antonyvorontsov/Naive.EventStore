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
        var cancellationToken = TestContext.Current.CancellationToken;
        await _container.StartAsync(cancellationToken);
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        var schema = new CommandDefinition(Sql.PartitionedEventStore, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(schema);

        var now = DateTimeOffset.UtcNow;
        foreach (var date in new[] { now.AddMonths(-1), now, now.AddMonths(1) })
        {
            var sql = Sql.CreateMonthlyPartition(new MonthlyPartition(date));
            await connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: cancellationToken));
        }
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
