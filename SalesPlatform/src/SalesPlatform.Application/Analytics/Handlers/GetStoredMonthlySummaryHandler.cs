using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetStoredMonthlySummaryHandler(
    ILogger<GetStoredMonthlySummaryHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetStoredMonthlySummaryQuery, MonthlySummary>
{
    public async Task<MonthlySummary> Handle(
        GetStoredMonthlySummaryQuery query,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        var json = await repository.Analytics.GetMonthlySummaryPayload(
            query.Year,
            query.Month,
            cancellationToken
        );

        if (json == null)
        {
            throw new NotFoundException(
                $"Monthly summary for {query.Year}-{query.Month} not generated yet."
            );
        }

        logger.LogInformation(
            "Employee {EmployeeId} fetched stored monthly summary for {Year}-{Month}",
            currentUser.EmployeeId,
            query.Year,
            query.Month
        );

        return JsonSerializer.Deserialize<MonthlySummary>(json)!;
    }
}
