namespace SalesPlatform.Application.Common;

public static class DateTimeHelpers
{
    public static (DateTime start, DateTime end) GetCurrentQuarter()
    {
        return GetQuarterRange(DateTime.UtcNow);
    }

    public static (DateTime start, DateTime end) GetQuarterRange(DateTime referenceDate)
    {
        var quarter = (referenceDate.Month - 1) / 3;
        var start = new DateTime(referenceDate.Year, quarter * 3 + 1, 1);
        var end = start.AddMonths(3);

        return (start, end);
    }

    public static DateTime ClampTo(this DateTime value, DateTime max)
    {
        return value > max ? max : value;
    }
}
