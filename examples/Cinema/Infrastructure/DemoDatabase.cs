using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Naive.EventStore.PostgreSQL.Migrations;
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
            var now = DateTime.UtcNow;
            var next = now.AddMonths(1);
            var sql = string.Join(
                Environment.NewLine,
                Sql.PartitionedEventStore,
                Sql.CreateMonthlyPartition(now.Year, now.Month),
                Sql.CreateMonthlyPartition(next.Year, next.Month));
            var result = await database.ExecScriptAsync(sql, cancellationToken);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException(result.Stderr);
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
