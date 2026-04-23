using System.ComponentModel.DataAnnotations;

namespace SalesPlatform.Application.Analytics;

internal static class ActivityReportValidation
{
    public static void ValidateDateRange(
        DateTime startDate,
        DateTime endDate,
        ActivityReportOptions options
    )
    {
        if (startDate >= endDate)
        {
            throw new ValidationException("Invalid date range.");
        }

        if ((endDate - startDate).TotalDays > options.MaxRangeDays)
        {
            throw new ValidationException(
                $"Activity reports cannot span more than {options.MaxRangeDays} days."
            );
        }
    }
}
