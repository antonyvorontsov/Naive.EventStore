using System;
using Naive.EventStore.PostgreSQL.Migrations;
using Shouldly;
using Xunit;

namespace Naive.EventStore.UnitTests;

public sealed class MonthlyPartitionTests
{
    [Fact]
    public void CreateMonthlyPartition_LocalNewYearInPreviousUtcMonth_UsesDecemberBounds()
    {
        // Arrange
        var instant = new DateTimeOffset(2027, 1, 1, 1, 0, 0, TimeSpan.FromHours(3));

        // Act
        var sql = Sql.CreateMonthlyPartition(new MonthlyPartition(instant));

        // Assert
        sql.ShouldContain("events_2026_12");
        sql.ShouldContain("FROM ('2026-12-01 00:00:00+00')");
        sql.ShouldContain("TO ('2027-01-01 00:00:00+00')");
        sql.ShouldBe(Sql.CreateMonthlyPartition(2026, 12));
    }

    [Fact]
    public void Constructor_LeapDay_CoversEntireFebruary()
    {
        // Arrange
        var instant = new DateTimeOffset(2024, 2, 29, 23, 59, 59, TimeSpan.Zero);

        // Act
        var partition = new MonthlyPartition(instant);

        // Assert
        partition.Start.ShouldBe(new DateOnly(2024, 2, 1));
        partition.EndExclusive.ShouldBe(new DateOnly(2024, 3, 1));
    }
}
