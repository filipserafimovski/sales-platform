namespace SalesPlatform.Domain.Analytics;

public sealed record ActivityRow(
    DateTime DateTime,
    string ActivityType,
    string LeadName,
    string LeadEmail
);
