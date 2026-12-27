using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Naive.EventStore.PostgreSQL.Parameters;
using Npgsql;

namespace Naive.EventStore.PostgreSQL;

internal sealed class PostgresEventStore(IEventStoreConnectionFactory factory) : IEventStore
{
    public async Task<bool> ExistsAsync(StreamId streamId, CancellationToken cancellationToken)
    {
        const string sql =
            $"SELECT EXISTS(SELECT 1 FROM streams WHERE stream_id = @{nameof(ExistsParameters.StreamId)})";
        var command = new CommandDefinition(sql, new ExistsParameters(streamId), cancellationToken: cancellationToken);
        await using var connection = await factory.OpenConnectionAsync(streamId, cancellationToken);
        return await connection.QuerySingleAsync<bool>(command);
    }

    public async Task<StreamVersion> AppendAsync(
        StreamId streamId,
        StreamVersion expectedVersion,
        IReadOnlyList<EventData> events,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Count == 0)
        {
            throw new ArgumentException("An append requires at least one event.", nameof(events));
        }

        await using var connection = await factory.OpenConnectionAsync(streamId, cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var stream = expectedVersion.IsNew
            ? await CreateStreamAsync(connection, transaction, streamId, events.Count, cancellationToken)
            : await UpdateStreamAsync(
                connection,
                transaction,
                streamId,
                expectedVersion,
                events.Count,
                cancellationToken);
        if (stream is null)
        {
            throw new OptimisticConcurrencyException(streamId, expectedVersion);
        }

        await InsertEventsAsync(connection, transaction, streamId, stream, events, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StreamVersion(stream.Version);
    }

    private static Task<StreamRow?> CreateStreamAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        StreamId streamId,
        int count,
        CancellationToken cancellationToken)
    {
        const string sql = $"""
            INSERT INTO streams (stream_id, version, created_at, updated_at)
            VALUES (@{nameof(CreateStreamParameters.StreamId)}, @{nameof(CreateStreamParameters.Version)}, now(), now())
            ON CONFLICT (stream_id) DO NOTHING
            RETURNING version AS {nameof(StreamRow.Version)}, created_at AS {nameof(StreamRow.CreatedAt)}
            """;

        var command = new CommandDefinition(
            sql,
            new CreateStreamParameters(streamId, count),
            transaction,
            cancellationToken: cancellationToken);
        return connection.QuerySingleOrDefaultAsync<StreamRow>(command);
    }

    private static Task<StreamRow?> UpdateStreamAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        StreamId streamId,
        StreamVersion expectedVersion,
        int count,
        CancellationToken cancellationToken)
    {
        const string sql = $"""
            UPDATE streams SET version = @{nameof(UpdateStreamParameters.Version)}, updated_at = now()
            WHERE stream_id = @{nameof(UpdateStreamParameters.StreamId)}
              AND version = @{nameof(UpdateStreamParameters.ExpectedVersion)}
            RETURNING version AS {nameof(StreamRow.Version)}, created_at AS {nameof(StreamRow.CreatedAt)}
            """;

        var command = new CommandDefinition(
            sql,
            new UpdateStreamParameters(streamId, expectedVersion, count),
            transaction,
            cancellationToken: cancellationToken);
        return connection.QuerySingleOrDefaultAsync<StreamRow>(command);
    }

    private static async Task InsertEventsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        StreamId streamId,
        StreamRow stream,
        IReadOnlyList<EventData> events,
        CancellationToken cancellationToken)
    {
        const string sql = $"""
            INSERT INTO events (
                stream_id,
                number,
                event_type,
                event_data,
                metadata,
                occurred_at,
                stream_created_at)
            SELECT @{nameof(InsertEventsParameters.StreamId)},
                   @{nameof(InsertEventsParameters.PreviousVersion)} + e.position,
                   e.name,
                   e.data,
                   e.metadata,
                   e.occurred_at,
                   @{nameof(InsertEventsParameters.CreatedAt)}
            FROM unnest(
                @{nameof(InsertEventsParameters.Names)}::text[],
                @{nameof(InsertEventsParameters.Payloads)}::jsonb[],
                @{nameof(InsertEventsParameters.Metadata)}::jsonb[],
                @{nameof(InsertEventsParameters.Times)}::timestamptz[])
            WITH ORDINALITY AS e(name, data, metadata, occurred_at, position)
            """;

        var command = new CommandDefinition(
            sql,
            new InsertEventsParameters(streamId, stream.Version, stream.CreatedAt, events),
            transaction,
            cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }

    public Task<IReadOnlyList<StoredEvent>> ReadAsync(StreamId streamId, CancellationToken cancellationToken)
        => ReadRangeAsync(streamId, StreamVersion.Zero, to: null, cancellationToken);

    public Task<IReadOnlyList<StoredEvent>> ReadAsync(
        StreamId streamId,
        StreamVersion from,
        CancellationToken cancellationToken)
        => ReadRangeAsync(streamId, from, to: null, cancellationToken);

    public Task<IReadOnlyList<StoredEvent>> ReadAsync(
        StreamId streamId,
        StreamVersion from,
        StreamVersion to,
        CancellationToken cancellationToken)
        => ReadRangeAsync(streamId, from, to, cancellationToken);

    private async Task<IReadOnlyList<StoredEvent>> ReadRangeAsync(
        StreamId streamId,
        StreamVersion from,
        StreamVersion? to,
        CancellationToken cancellationToken)
    {
        if (from.Value > to?.Value)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "The range ends before it starts.");
        }

        const string sql = $"""
            SELECT number AS {nameof(EventRow.Number)},
                   event_type AS {nameof(EventRow.EventType)},
                   event_data AS {nameof(EventRow.Data)},
                   metadata AS {nameof(EventRow.Metadata)},
                   occurred_at AS {nameof(EventRow.OccurredAt)}
            FROM events
            WHERE stream_id = @{nameof(ReadRangeParameters.StreamId)}
              AND stream_created_at = (
                  SELECT created_at FROM streams WHERE stream_id = @{nameof(ReadRangeParameters.StreamId)})
              AND number BETWEEN @{nameof(ReadRangeParameters.First)} AND @{nameof(ReadRangeParameters.Last)}
            ORDER BY number
            """;
        var command = new CommandDefinition(
            sql,
            new ReadRangeParameters(streamId, from, to),
            cancellationToken: cancellationToken);
        IEnumerable<EventRow> rows;
        await using (var connection = await factory.OpenConnectionAsync(streamId, cancellationToken))
        {
            rows = await connection.QueryAsync<EventRow>(command);
        }

        return rows.Select(row => row.ToStoredEvent(streamId)).ToArray();
    }

    private sealed record StreamRow(long Version, DateTime CreatedAt);

    private sealed record EventRow(long Number, string EventType, string Data, string Metadata, DateTime OccurredAt)
    {
        public StoredEvent ToStoredEvent(StreamId streamId) => new(
            streamId,
            new StreamVersion(Number),
            EventType,
            Data,
            JsonSerializer.Deserialize<Dictionary<string, string>>(Metadata)
                ?? throw new JsonException("Expected an object for event metadata."),
            OccurredAt);
    }
}
