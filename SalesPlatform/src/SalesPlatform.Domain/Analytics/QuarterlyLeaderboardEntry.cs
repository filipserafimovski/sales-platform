using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Analytics;

public sealed record QuarterlyLeaderboardEntry(
    long EmployeeId,
    string EmployeeName,
    EmployeeRole EmployeeRole,
    long? ManagerId,
    string? ManagerName,
    decimal Revenue,
    int Rank
);
