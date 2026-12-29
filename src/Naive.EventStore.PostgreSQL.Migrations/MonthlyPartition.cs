using System;

namespace Naive.EventStore.PostgreSQL.Migrations;

/// <summary>One UTC calendar month, from Start up to but excluding EndExclusive.</summary>
public readonly record struct MonthlyPartition
{
    public DateOnly Start { get; }
    public DateOnly EndExclusive => Start.AddMonths(1);

    public MonthlyPartition(DateTimeOffset instant)
        : this(instant.UtcDateTime.Year, instant.UtcDateTime.Month) { }

    internal MonthlyPartition(int year, int month) => Start = new DateOnly(year, month, 1);
}
