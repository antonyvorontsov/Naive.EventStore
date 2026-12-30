namespace Naive.EventStore.PostgreSQL.Rows;

internal sealed record SnapshotRow(long Version, string Data);
