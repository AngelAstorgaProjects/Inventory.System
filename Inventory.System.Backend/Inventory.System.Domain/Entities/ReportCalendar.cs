using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

// Reports cover complete local periods: days, weeks from Monday to Sunday, or months.
// A schedule is due at the start of the period that follows the one it reports.
public static class ReportCalendar
{
    // First period start strictly after the instant
    public static DateTimeOffset NextRun(ReportFrequency frequency, TimeZoneInfo zone, DateTimeOffset after) =>
        ToInstant(Add(frequency, PeriodStart(frequency, zone, after), 1), zone);

    // From the first period not sent to the last complete one. To is exclusive.
    public static (DateTimeOffset From, DateTimeOffset To) PendingPeriod(
        ReportFrequency frequency, TimeZoneInfo zone, DateTimeOffset nextRunAt, DateTimeOffset now) => (
        ToInstant(Add(frequency, PeriodStart(frequency, zone, nextRunAt), -1), zone),
        ToInstant(PeriodStart(frequency, zone, now), zone));

    // Local date on which the period that contains the instant starts
    private static DateTime PeriodStart(ReportFrequency frequency, TimeZoneInfo zone, DateTimeOffset instant)
    {
        var day = TimeZoneInfo.ConvertTime(instant, zone).Date;
        return frequency switch
        {
            ReportFrequency.Daily => day,
            ReportFrequency.Weekly => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            ReportFrequency.Monthly => day.AddDays(1 - day.Day),
            _ => throw new ArgumentOutOfRangeException(nameof(frequency))
        };
    }

    private static DateTime Add(ReportFrequency frequency, DateTime start, int periods) => frequency switch
    {
        ReportFrequency.Daily => start.AddDays(periods),
        ReportFrequency.Weekly => start.AddDays(7 * periods),
        ReportFrequency.Monthly => start.AddMonths(periods),
        _ => throw new ArgumentOutOfRangeException(nameof(frequency))
    };

    // A clock change can skip midnight, and the day starts later, or repeat it, and the day starts at the first one
    private static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
    {
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(30);
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
