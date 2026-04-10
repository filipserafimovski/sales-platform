namespace SalesPlatform.Application.Common;

public static class DateTimeHelpers
{
    public static (DateTime start, DateTime end) GetCurrentQuarter()
    {
        var now = DateTime.UtcNow;
        var quarter = (now.Month - 1) / 3; // Q1 = 0, Q2 = 1, Q3 = 2, Q3 = 4

        var start = new DateTime(now.Year, quarter * 3 + 1, 1);
        var end = start.AddMonths(3);

        return (start, end);
    }
    
    public static DateTime ClampTo(this DateTime value, DateTime max)
    {
        return value > max ? max : value;
    }
}
