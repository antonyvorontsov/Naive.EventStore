using System.Threading;
using System.Threading.Tasks;
using Dapper;

namespace Naive.EventStore.PostgreSQL;

internal sealed class PostgresSnapshotStore(IEventStoreConnectionFactory factory) : ISnapshotStore
{
    public async Task<Snapshot?> LoadAsync(StreamId streamId, CancellationToken cancellationToken)
    {
        const string sql = $"""
            SELECT s.snapshot_version AS {nameof(SnapshotRow.Version)},
                   s.stream_data AS {nameof(SnapshotRow.Data)}
            FROM snapshots s JOIN streams st ON s.stream_id = st.stream_id
            WHERE s.stream_id = @{nameof(LoadSnapshotParameters.StreamId)}
              AND s.snapshot_version <= st.version
            """;

        var command = new CommandDefinition(
            sql,
            new LoadSnapshotParameters(streamId),
            cancellationToken: cancellationToken);
        await using var connection = await factory.OpenConnectionAsync(streamId, cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<SnapshotRow>(command);
        return row == null ? null : new Snapshot(streamId, new StreamVersion(row.Version), row.Data);
    }

    public async Task StoreAsync(Snapshot snapshot, CancellationToken cancellationToken)
    {
        const string sql = $"""
            INSERT INTO snapshots (stream_id, snapshot_version, stream_data, updated_at)
            VALUES (
                @{nameof(StoreSnapshotParameters.StreamId)},
                @{nameof(StoreSnapshotParameters.Version)},
                @{nameof(StoreSnapshotParameters.Data)}::jsonb,
                now())
            ON CONFLICT (stream_id) DO UPDATE
            SET snapshot_version = excluded.snapshot_version,
                stream_data = excluded.stream_data,
                updated_at = excluded.updated_at
            WHERE snapshots.snapshot_version < excluded.snapshot_version
            """;

        var command = new CommandDefinition(
            sql,
            new StoreSnapshotParameters(snapshot),
            cancellationToken: cancellationToken);
        await using var connection = await factory.OpenConnectionAsync(snapshot.StreamId, cancellationToken);
        await connection.ExecuteAsync(command);
    }

    private sealed class LoadSnapshotParameters(StreamId streamId)
    {
        public string StreamId { get; } = streamId.Value;
    }

    private sealed class StoreSnapshotParameters(Snapshot snapshot)
    {
        public string StreamId { get; } = snapshot.StreamId.Value;
        public long Version { get; } = snapshot.Version.Value;
        public string Data { get; } = snapshot.Data;
    }

    private sealed record SnapshotRow(long Version, string Data);
}
