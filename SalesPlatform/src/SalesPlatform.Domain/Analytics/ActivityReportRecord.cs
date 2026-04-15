using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Analytics;

public sealed record ActivityReportRecord(
    string ReportId,
    long EmployeeId,
    long RequestedBy,
    DateTime StartDate,
    DateTime EndDate,
    ActivityReportStatus Status,
    string? FilePath,
    string? FileName,
    string? ErrorMessage,
    DateTime CreatedAt,
    DateTime? CompletedAt
);
