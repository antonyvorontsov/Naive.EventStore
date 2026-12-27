using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore.Configuration;
using Naive.EventStore.IntegrationTests.Infrastructure;
using Naive.EventStore.IntegrationTests.Infrastructure.Parameters;
using Naive.EventStore.PostgreSQL;
using Npgsql;
using Shouldly;
using Xunit;

namespace Naive.EventStore.IntegrationTests;

[Collection<DatabaseCollection>]
public sealed class StorageTests(Database database) : IAsyncDisposable
{
    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task UsePostgreSql_ExternalDataSource_RemainsUsableAfterProviderDisposal()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var id = new StreamId(Guid.NewGuid().ToString());
        await using var source = NpgsqlDataSource.Create(database.ConnectionString);
        var services = new ServiceCollection();
        services.AddEventStore(store => store.UsePostgreSql(source));

        // Act
        await using (var provider = services.BuildServiceProvider())
        {
            await provider.GetRequiredService<IEventStore>().ExistsAsync(id, token);
        }

        // Assert
        await using var connection = await source.OpenConnectionAsync(token);
        connection.State.ShouldBe(System.Data.ConnectionState.Open);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task UsePostgreSql_ConnectionString_IsolatesHostDataSource()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var id = new StreamId(Guid.NewGuid().ToString());
        var hostSettings = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "host_db" };
        await using var host = NpgsqlDataSource.Create(hostSettings.ConnectionString);
        var services = new ServiceCollection();
        services.AddSingleton(host);
        services.AddEventStore(store => store.UsePostgreSql(database.ConnectionString));

        // Act
        await using var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredService<IEventStoreConnectionFactory>();
        await using var connection = await factory.OpenConnectionAsync(id, token);

        // Assert
        provider.GetServices<NpgsqlDataSource>().Single().ShouldBeSameAs(host);
        connection.Database.ShouldBe(new NpgsqlConnectionStringBuilder(database.ConnectionString).Database);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task ReadAsync_InclusiveRange_PreservesOrderMetadataAndOccurrenceTime()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var version = await store.AppendAsync(id, StreamVersion.Zero, [Event("1"), Event("2")], token);
        var latest = await store.AppendAsync(id, version, [Event("3")], token);

        // Act
        var events = await store.ReadAsync(id, new StreamVersion(2), new StreamVersion(3), token);

        // Assert
        version.Value.ShouldBe(2);
        latest.Value.ShouldBe(3);
        (await store.ExistsAsync(id, token)).ShouldBeTrue();
        events.Select(e => e.Number.Value).ShouldBe(new long[] { 2, 3 });
        events.Select(e => e.Data).ShouldBe(new[] { "2", "3" });
        events[0].Metadata["actor"].ShouldBe("test");
        events[0].OccurredAt.ShouldBe(Event().OccurredAt);
        (await store.ReadAsync(id, new StreamVersion(3), token)).Count.ShouldBe(1);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_ConcurrentWriters_OnlyOneCommits()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var version = await store.AppendAsync(id, StreamVersion.Zero, [Event()], token);

        // Act
        var results = await Task.WhenAll(
            TryAppendAsync(store, id, version, token),
            TryAppendAsync(store, id, version, token));

        // Assert
        results.Count(success => success).ShouldBe(1);
        (await store.ReadAsync(id, token)).Count.ShouldBe(3);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task ReadAsync_MissingStream_ReturnsEmptyHistory()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());

        // Act
        var events = await store.ReadAsync(id, token);

        // Assert
        events.ShouldBeEmpty();
        (await store.ExistsAsync(id, token)).ShouldBeFalse();
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_ExistingStream_ZeroExpectedVersion_RejectsBatch()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        await store.AppendAsync(id, StreamVersion.Zero, [Event()], token);

        // Act
        var error = await Record.ExceptionAsync(() => store.AppendAsync(id, StreamVersion.Zero, [Event()], token));

        // Assert
        error.ShouldBeOfType<OptimisticConcurrencyException>();
        (await store.ReadAsync(id, token)).Count.ShouldBe(1);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_MissingStream_PositiveExpectedVersion_RejectsBatch()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var version = new StreamVersion(1);

        // Act
        var error = await Record.ExceptionAsync(() => store.AppendAsync(id, version, [Event()], token));

        // Assert
        error.ShouldBeOfType<OptimisticConcurrencyException>();
        (await store.ExistsAsync(id, token)).ShouldBeFalse();
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_EmptyBatch_RejectsWithoutCreatingStream()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var events = Array.Empty<EventData>();

        // Act
        var error = await Record.ExceptionAsync(() => store.AppendAsync(id, StreamVersion.Zero, events, token));

        // Assert
        error.ShouldBeOfType<ArgumentException>();
        (await store.ExistsAsync(id, token)).ShouldBeFalse();
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_InvalidJson_RollsBackVersionAndWholeBatch()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var version = await store.AppendAsync(id, StreamVersion.Zero, [Event()], token);

        // Act
        var error = await Record.ExceptionAsync(() =>
            store.AppendAsync(id, version, [Event(), Event("{")], token));

        // Assert
        error.ShouldBeOfType<PostgresException>();
        (await store.ReadAsync(id, token)).Count.ShouldBe(1);
        (await store.AppendAsync(id, version, [Event()], token)).Value.ShouldBe(2);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task AppendAsync_OlderStream_UsesOriginalPartition()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var created = DateTime.UtcNow.AddMonths(-1);
        await SeedStreamAsync(id, created, token);

        // Act
        await store.AppendAsync(id, new StreamVersion(1), [Event()], token);

        // Assert
        var partitions = await ReadPartitionsAsync(id, token);
        partitions.Single().ShouldBe($"events_{created:yyyy_MM}");
        (await store.ReadAsync(id, token)).Count.ShouldBe(2);
    }

    [Fact(Timeout = TestTimeout.Milliseconds)]
    public async Task StoreAsync_DelayedSnapshot_PreservesNewerState()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var store = GetStore<IEventStore>();
        var id = new StreamId(Guid.NewGuid().ToString());
        var snapshots = GetStore<ISnapshotStore>();
        await store.AppendAsync(id, StreamVersion.Zero, [Event(), Event()], token);
        var latest = new Snapshot(id, new StreamVersion(2), "2");
        await snapshots.StoreAsync(latest, token);

        // Act
        await snapshots.StoreAsync(new Snapshot(id, new StreamVersion(1), "1"), token);

        // Assert
        (await snapshots.LoadAsync(id, token)).ShouldBe(latest);
    }

    private ServiceProvider? _provider;

    private T GetStore<T>() where T : notnull
    {
        _provider ??= new ServiceCollection()
            .AddEventStore(builder => builder.UsePostgreSql(database.ConnectionString))
            .BuildServiceProvider();
        return _provider.GetRequiredService<T>();
    }

    private static EventData Event(string payload = "{}") =>
        new(
            "created",
            payload,
            new Dictionary<string, string> { ["actor"] = "test" },
            DateTimeOffset.Parse("2023-01-02T03:04:05+03:00"));

    private static async Task<bool> TryAppendAsync(
        IEventStore store,
        StreamId id,
        StreamVersion version,
        CancellationToken cancellationToken)
    {
        try
        {
            await store.AppendAsync(id, version, [Event(), Event()], cancellationToken);
            return true;
        }
        catch (OptimisticConcurrencyException)
        {
            return false;
        }
    }

    private async Task SeedStreamAsync(StreamId id, DateTime created, CancellationToken cancellationToken)
    {
        const string insert = $"""
            INSERT INTO streams VALUES (
                @{nameof(SeedStreamParameters.StreamId)}, 1,
                @{nameof(SeedStreamParameters.Created)}, @{nameof(SeedStreamParameters.Created)});
            INSERT INTO events (stream_id, number, event_type, event_data, metadata, occurred_at, stream_created_at)
            VALUES (
                @{nameof(SeedStreamParameters.StreamId)}, 1, 'created', jsonb_build_object(), jsonb_build_object(),
                @{nameof(SeedStreamParameters.Created)}, @{nameof(SeedStreamParameters.Created)});
            """;
        var command = new CommandDefinition(
            insert,
            new SeedStreamParameters(id, created),
            cancellationToken: cancellationToken);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.ExecuteAsync(command);
    }

    private async Task<IEnumerable<string>> ReadPartitionsAsync(StreamId id, CancellationToken cancellationToken)
    {
        const string select = $"""
            SELECT DISTINCT tableoid::regclass::text FROM events
            WHERE stream_id = @{nameof(PartitionParameters.StreamId)}
            """;
        var command = new CommandDefinition(select, new PartitionParameters(id), cancellationToken: cancellationToken);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        return await connection.QueryAsync<string>(command);
    }

    public ValueTask DisposeAsync() => _provider?.DisposeAsync() ?? ValueTask.CompletedTask;
}
