using System;
using System.Globalization;

namespace Naive.EventStore.PostgreSQL.Migrations;

public static class Sql
{
    /// <summary>Creates the event store tables. Provision partitions separately before the first append.</summary>
    public const string PartitionedEventStore = """
        CREATE TABLE IF NOT EXISTS streams (
            stream_id text PRIMARY KEY,
            version bigint NOT NULL CHECK (version >= 0),
            created_at timestamptz NOT NULL,
            updated_at timestamptz NOT NULL
        );

        CREATE TABLE IF NOT EXISTS events (
            id bigserial NOT NULL,
            stream_id text NOT NULL,
            number bigint NOT NULL CHECK (number > 0),
            event_type text NOT NULL,
            event_data jsonb NOT NULL,
            metadata jsonb NOT NULL,
            occurred_at timestamptz NOT NULL,
            stream_created_at timestamptz NOT NULL,
            PRIMARY KEY (id, stream_created_at),
            UNIQUE (stream_id, number, stream_created_at)
        ) PARTITION BY RANGE (stream_created_at);

        CREATE TABLE IF NOT EXISTS snapshots (
            stream_id text PRIMARY KEY,
            snapshot_version bigint NOT NULL CHECK (snapshot_version > 0),
            stream_data jsonb NOT NULL,
            updated_at timestamptz NOT NULL
        );
        """;

    /// <summary>Builds the partition DDL for streams created in the given UTC month.</summary>
    public static string CreateMonthlyPartition(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"""
            CREATE TABLE IF NOT EXISTS events_{start:yyyy_MM} PARTITION OF events
            FOR VALUES FROM ('{start:yyyy-MM-dd} 00:00:00+00') TO ('{end:yyyy-MM-dd} 00:00:00+00');
            """);
    }
}
