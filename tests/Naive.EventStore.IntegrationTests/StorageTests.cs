using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore.PostgreSQL;
using Npgsql;
using Shouldly;
using Xunit;

namespace Naive.EventStore.IntegrationTests;

public sealed partial class StorageTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly StreamId _id = new(Guid.NewGuid().ToString());
    private readonly ServiceProvider _provider = new ServiceCollection()
        .AddEventStore(builder => builder.UsePostgreSql(database.ConnectionString))
        .BuildServiceProvider();
    private IEventStore Store => _provider.GetRequiredService<IEventStore>();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;
    public ValueTask DisposeAsync() => _provider.DisposeAsync();

    private static EventData Event(string payload = "{}") =>
        new(
            "created",
            payload,
            new Dictionary<string, string> { ["actor"] = "test" },
            DateTimeOffset.Parse("2023-01-02T03:04:05+03:00"));

    [Fact]
    public async Task ConnectionStringRegistrationIsIsolatedFromTheHostDataSource()
    {
        var hostSettings = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "host_db" };
        await using var host = NpgsqlDataSource.Create(hostSettings.ConnectionString);
        var services = new ServiceCollection();
        services.AddSingleton(host);
        services.AddEventStore(store => store.UsePostgreSql(database.ConnectionString));

        await using var provider = services.BuildServiceProvider();
        provider.GetServices<NpgsqlDataSource>().Single().ShouldBeSameAs(host);
        var factory = provider.GetRequiredService<IEventStoreConnectionFactory>();
        await using var connection = await factory.OpenConnectionAsync(_id, Token);
        connection.Database.ShouldBe(new NpgsqlConnectionStringBuilder(database.ConnectionString).Database);
    }

    [Fact]
    public async Task AppendAndReadPreserveOrderRangesMetadataAndOccurrenceTime()
    {
        (await Store.ExistsAsync(_id, Token)).ShouldBeFalse();
        (await Store.ReadAsync(_id, Token)).ShouldBeEmpty();
        var version = await Store.AppendAsync(_id, StreamVersion.Zero, [Event("1"), Event("2")], Token);
        version.ShouldBe(new StreamVersion(2));
        (await Store.ExistsAsync(_id, Token)).ShouldBeTrue();
        (await Store.AppendAsync(_id, version, [Event("3")], Token)).Value.ShouldBe(3);
        var events = await Store.ReadAsync(_id, new StreamVersion(2), new StreamVersion(3), Token);
        events.Select(e => e.Number.Value).ShouldBe(new long[] { 2, 3 });
        events.Select(e => e.Data).ShouldBe(new[] { "2", "3" });
        events[0].Metadata["actor"].ShouldBe("test");
        events[0].OccurredAt.ShouldBe(Event().OccurredAt);
        (await Store.ReadAsync(_id, new StreamVersion(3), Token)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ConcurrentWritersCannotBothCommit()
    {
        var version = await Store.AppendAsync(_id, StreamVersion.Zero, [Event()], Token);
        async Task<bool> WriteAsync()
        {
            try
            {
                await Store.AppendAsync(_id, version, [Event(), Event()], Token);
                return true;
            }
            catch (OptimisticConcurrencyException)
            {
                return false;
            }
        }

        var results = await Task.WhenAll(WriteAsync(), WriteAsync());
        results.Count(success => success).ShouldBe(1);
        (await Store.ReadAsync(_id, Token)).Count.ShouldBe(3);
    }

    [Fact]
    public async Task RejectsMissingOrAlreadyCreatedStreamAndEmptyBatch()
    {
        await Should.ThrowAsync<OptimisticConcurrencyException>(() =>
            Store.AppendAsync(_id, new StreamVersion(1), [Event()], Token));
        await Should.ThrowAsync<ArgumentException>(() =>
            Store.AppendAsync(_id, StreamVersion.Zero, [], Token));
        (await Store.ExistsAsync(_id, Token)).ShouldBeFalse();
        await Store.AppendAsync(_id, StreamVersion.Zero, [Event()], Token);
        await Should.ThrowAsync<OptimisticConcurrencyException>(() =>
            Store.AppendAsync(_id, StreamVersion.Zero, [Event()], Token));
    }

    [Fact]
    public async Task InvalidJsonRollsBackVersionAndWholeBatch()
    {
        var version = await Store.AppendAsync(_id, StreamVersion.Zero, [Event()], Token);
        await Should.ThrowAsync<PostgresException>(() =>
            Store.AppendAsync(_id, version, [Event(), Event("{")], Token));
        (await Store.ReadAsync(_id, Token)).Count.ShouldBe(1);
        (await Store.AppendAsync(_id, version, [Event()], Token)).Value.ShouldBe(2);
    }

    [Fact]
    public async Task AppendToOlderStreamUsesOriginalPartition()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        var created = DateTime.UtcNow.AddMonths(-1);
        const string insert = $"""
            INSERT INTO streams VALUES (
                @{nameof(SeedStreamParameters.StreamId)}, 1,
                @{nameof(SeedStreamParameters.Created)}, @{nameof(SeedStreamParameters.Created)});
            INSERT INTO events (stream_id, number, event_type, event_data, metadata, occurred_at, stream_created_at)
            VALUES (
                @{nameof(SeedStreamParameters.StreamId)}, 1, 'created', jsonb_build_object(), jsonb_build_object(),
                @{nameof(SeedStreamParameters.Created)}, @{nameof(SeedStreamParameters.Created)});
            """;
        await connection.ExecuteAsync(insert, new SeedStreamParameters(_id, created));
        await Store.AppendAsync(_id, new StreamVersion(1), [Event()], Token);
        const string select = $"""
            SELECT DISTINCT tableoid::regclass::text FROM events
            WHERE stream_id = @{nameof(PartitionParameters.StreamId)}
            """;
        var partitions = await connection.QueryAsync<string>(select, new PartitionParameters(_id));
        partitions.Single().ShouldBe($"events_{created:yyyy_MM}");
        (await Store.ReadAsync(_id, Token)).Count.ShouldBe(2);
    }

    private sealed class SeedStreamParameters(StreamId streamId, DateTime created)
    {
        public string StreamId { get; } = streamId.Value;
        public DateTime Created { get; } = created;
    }

    private sealed class PartitionParameters(StreamId streamId)
    {
        public string StreamId { get; } = streamId.Value;
    }

    [Fact]
    public async Task DelayedSnapshotCannotReplaceNewerState()
    {
        var snapshots = _provider.GetRequiredService<ISnapshotStore>();
        await Store.AppendAsync(_id, StreamVersion.Zero, [Event(), Event()], Token);
        var latest = new Snapshot(_id, new StreamVersion(2), "2");
        await snapshots.StoreAsync(latest, Token);
        await snapshots.StoreAsync(new Snapshot(_id, new StreamVersion(1), "1"), Token);
        (await snapshots.LoadAsync(_id, Token)).ShouldBe(latest);
    }
}
