namespace SalesPlatform.Domain.Validation;

public static class AnalyticsValidator
{
    public static void EnsureMonthIsClosed(int year, int month)
    {
        var now = DateTime.UtcNow;

        if (year == now.Year && month == now.Month)
        {
            throw new InvalidOperationException(
                "Cannot generate monthly summary for the current month. Month is still in progress"
            );
        }

        var requested = new DateTime(year, month, 1);

        if (requested > now)
        {
            throw new InvalidOperationException("Cannot generate summary for a future month.");
        }
    }
}
