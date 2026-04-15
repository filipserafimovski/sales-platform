using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GetActivityReportByIdQuery(string ReportId) : IQuery<ActivityReportRecord>;
