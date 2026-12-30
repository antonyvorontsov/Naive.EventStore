using System;

namespace Naive.EventStore.PostgreSQL.Rows;

internal sealed record StreamRow(long Version, DateTime CreatedAt);
