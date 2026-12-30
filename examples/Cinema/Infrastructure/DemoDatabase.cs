using System;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using Naive.EventStore.PostgreSQL.Migrations;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Cinema.Infrastructure;

internal static class DemoDatabase
{
    public static async Task<PostgreSqlContainer> StartAsync(CancellationToken cancellationToken)
    {
        var database = new PostgreSqlBuilder("postgres:18-alpine")
            .WithLogger(NullLogger.Instance)
            .Build();
        try
        {
            await database.StartAsync(cancellationToken);
            await using var connection = new NpgsqlConnection(database.GetConnectionString());
            await connection.OpenAsync(cancellationToken);
            var schema = new CommandDefinition(Sql.PartitionedEventStore, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(schema);

            var now = DateTimeOffset.UtcNow;
            foreach (var date in new[] { now, now.AddMonths(1) })
            {
                var sql = Sql.CreateMonthlyPartition(new MonthlyPartition(date));
                await connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: cancellationToken));
            }

            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }
}
