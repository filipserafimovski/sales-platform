namespace SalesPlatform.Application.Common.Locking;

public static class DistributedLockKeys
{
    public const string MonthlySummary = "lock:monthly-summary";

    public const string LeaderboardUpdate = "lock:leaderboard-update";

    public const string ClearExpiredNcl = "lock:clear-expired-ncl";

    public const string ClearInactiveLeads = "lock:clear-inactive-leads";

    public const string CleanupActivityReports = "lock:cleanup-activity-reports";

    public static string ReassignEmployees(long from, long to) =>
        $"lock:reassign-employees:{from}:{to}";

    public static string ActivityReport(long employeeId) => $"lock:activity-report:{employeeId}";

    public static string SendLeadInterestEmail(long leadId) => $"lock:lead-interest-email:{leadId}";
}
