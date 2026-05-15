using System.Globalization;

namespace SalesPlatform.Application.Common;

public static class TimeZoneHelpers
{
    public static TimeZoneInfo Resolve(string? timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };

    public static DateTime ToTimeZone(DateTime value, TimeZoneInfo timeZone)
    {
        var utcValue = ToUtc(value);

        return TimeZoneInfo.ConvertTimeFromUtc(utcValue, timeZone);
    }

    public static (DateTime FromUtc, DateTime ToUtc) GetUtcDayRange(
        DateTime timestamp,
        TimeZoneInfo timeZone
    )
    {
        var localTimestamp = ToTimeZone(timestamp, timeZone);
        var localStart = DateTime.SpecifyKind(localTimestamp.Date, DateTimeKind.Unspecified);
        var localEnd = localStart.AddDays(1);

        return (
            TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone),
            TimeZoneInfo.ConvertTimeToUtc(localEnd, timeZone)
        );
    }

    public static string FormatDateKey(DateTime value, TimeZoneInfo timeZone) =>
        ToTimeZone(value, timeZone).ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    public static string FormatDate(DateTime value, TimeZoneInfo timeZone) =>
        ToTimeZone(value, timeZone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string FormatDateTime(DateTime value, TimeZoneInfo timeZone) =>
        ToTimeZone(value, timeZone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
