using System.ComponentModel.DataAnnotations;
using SalesPlatform.Application.Common;

namespace SalesPlatform.Application.Analytics;

internal static class ActivityReportValidation
{
    public static void ValidateDateRange(DateTime startDate, DateTime endDate)
    {
        if (startDate >= endDate)
        {
            throw new ValidationException("Invalid date range.");
        }

        var maxRangeDays = EnvironmentSettings.GetInt("SALESPLATFORM_ACTIVITY_REPORT_MAX_DAYS", 31);
        if ((endDate - startDate).TotalDays > maxRangeDays)
        {
            throw new ValidationException(
                $"Activity reports cannot span more than {maxRangeDays} days."
            );
        }
    }
}
