using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Reports;

public sealed class ReportCalendarTests
{
    private static readonly TimeZoneInfo Mexico = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");

    // Mexico City is UTC-6 all year
    private static DateTimeOffset Local(string dateTime) => DateTimeOffset.Parse(dateTime + "-06:00");

    [Theory]
    [InlineData(ReportFrequency.Daily, "2026-12-09T00:00")]
    [InlineData(ReportFrequency.Weekly, "2026-12-14T00:00")]
    [InlineData(ReportFrequency.Monthly, "2027-01-01T00:00")]
    public void NextRun_ReturnsTheNextPeriodStart(ReportFrequency frequency, string expected)
    {
        var next = ReportCalendar.NextRun(frequency, Mexico, Local("2026-12-08T10:00"));

        Assert.Equal(Local(expected), next);
        // Npgsql only writes UTC instants
        Assert.Equal(TimeSpan.Zero, next.Offset);
    }

    [Theory]
    [InlineData(ReportFrequency.Daily, "2026-12-09T00:00", "2026-12-10T00:00")]
    [InlineData(ReportFrequency.Weekly, "2026-12-14T00:00", "2026-12-21T00:00")]
    [InlineData(ReportFrequency.Weekly, "2026-12-13T23:59", "2026-12-14T00:00")]
    public void NextRun_AtTheEdgeOfAPeriod_ReturnsTheFollowingStart(ReportFrequency frequency, string after, string expected) =>
        Assert.Equal(Local(expected), ReportCalendar.NextRun(frequency, Mexico, Local(after)));

    [Theory]
    [InlineData(ReportFrequency.Daily, "2026-12-09T00:00", "2026-12-09T03:00", "2026-12-08T00:00", "2026-12-09T00:00")]
    [InlineData(ReportFrequency.Weekly, "2026-12-14T00:00", "2026-12-14T03:00", "2026-12-07T00:00", "2026-12-14T00:00")]
    [InlineData(ReportFrequency.Monthly, "2027-01-01T00:00", "2027-01-01T03:00", "2026-12-01T00:00", "2027-01-01T00:00")]
    // Missed runs: one period with everything pending, up to the last complete one
    [InlineData(ReportFrequency.Daily, "2026-12-09T00:00", "2026-12-12T03:00", "2026-12-08T00:00", "2026-12-12T00:00")]
    [InlineData(ReportFrequency.Weekly, "2026-12-14T00:00", "2026-12-23T03:00", "2026-12-07T00:00", "2026-12-21T00:00")]
    public void PendingPeriod_CoversEveryCompletePeriodNotSent(ReportFrequency frequency, string nextRunAt, string now, string from, string to) =>
        Assert.Equal((Local(from), Local(to)), ReportCalendar.PendingPeriod(frequency, Mexico, Local(nextRunAt), Local(now)));

    // Havana changes the clock at midnight: one day starts at 01:00 and another has 00:00 twice.
    // A past year, because governments change future rules and each system updates its time zone data at its own pace.
    [Fact]
    public void Daily_WhenMidnightIsSkippedOrRepeated_LeavesNoGaps()
    {
        var havana = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");
        var run = ReportCalendar.NextRun(ReportFrequency.Daily, havana, DateTimeOffset.Parse("2025-01-01T12:00Z"));
        var lengths = new HashSet<double>();

        for (var i = 0; i < 400; i++)
        {
            var next = ReportCalendar.NextRun(ReportFrequency.Daily, havana, run);
            Assert.Equal((run, next), ReportCalendar.PendingPeriod(ReportFrequency.Daily, havana, next, next));
            lengths.Add((next - run).TotalHours);
            run = next;
        }

        Assert.Equal([23, 24, 25], lengths.Order());
    }
}
