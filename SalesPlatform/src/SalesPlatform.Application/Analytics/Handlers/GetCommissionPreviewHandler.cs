using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Commission.SalesManager;
using SalesPlatform.Domain.Commission.SalesRep;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetCommissionPreviewHandler(
    ILogger<GetCommissionPreviewHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetCommissionPreviewQuery, CommissionPreview>
{
    public async Task<CommissionPreview> Handle(
        GetCommissionPreviewQuery query,
        CancellationToken cancellationToken
    )
    {
        await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
            currentUser,
            query.EmployeeId,
            repository.Employees.IsManagedBy,
            cancellationToken
        );

        var employee =
            await repository.Employees.GetById(query.EmployeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with Id = {query.EmployeeId} not found.");

        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1);
        var end = start.AddMonths(1);

        decimal totalRevenue;
        decimal commission;
        decimal commissionRatePercent;

        switch (employee.Role)
        {
            case EmployeeRole.SalesRep:
                totalRevenue = await GetSalesRepRevenue(start, end, employee.Id, cancellationToken);
                commission = SalesRepCommissionStrategyFactory
                    .Get(totalRevenue)
                    .Calculate(totalRevenue);
                commissionRatePercent = GetSalesRepRatePercent(totalRevenue);
                break;
            case EmployeeRole.SalesManager:
                totalRevenue = await GetSalesManagerRevenue(
                    start,
                    end,
                    employee.Id,
                    cancellationToken
                );
                commission = SalesManagerCommissionStrategyFactory
                    .Get(totalRevenue)
                    .Calculate(totalRevenue);
                commissionRatePercent = GetSalesManagerRatePercent(totalRevenue);
                break;
            default:
                throw new InvalidOperationException(
                    "User role not supported for commission preview."
                );
        }

        logger.LogInformation(
            "Commission preview for employee {TargetEmployeeId} fetched by employee {EmployeeId}",
            query.EmployeeId,
            currentUser.EmployeeId
        );

        return new CommissionPreview(totalRevenue, commission, commissionRatePercent);
    }

    private async Task<decimal> GetSalesRepRevenue(
        DateTime start,
        DateTime end,
        long employeeId,
        CancellationToken cancellationToken
    )
    {
        var result = await repository.Analytics.GetRevenueBySalesRep(
            start,
            end,
            cancellationToken,
            employeeId
        );
        return result.FirstOrDefault()?.Revenue ?? 0m;
    }

    private async Task<decimal> GetSalesManagerRevenue(
        DateTime start,
        DateTime end,
        long employeeId,
        CancellationToken cancellationToken
    )
    {
        var result = await repository.Analytics.GetRevenueBySalesManager(
            start,
            end,
            cancellationToken,
            employeeId
        );
        return result.FirstOrDefault()?.Revenue ?? 0m;
    }

    private static decimal GetSalesRepRatePercent(decimal totalRevenue)
    {
        return SalesRepCommissionStrategyFactory.Get(totalRevenue) switch
        {
            Tier2SalesRepCommissionStrategy => ToPercent(
                CommissionConstants.Tier2SalesRepMultiplier
            ),
            Tier1SalesRepCommissionStrategy => ToPercent(
                CommissionConstants.Tier1SalesRepMultiplier
            ),
            _ => ToPercent(CommissionConstants.BaseSalesRepMultiplier),
        };
    }

    private static decimal GetSalesManagerRatePercent(decimal totalRevenue)
    {
        return SalesManagerCommissionStrategyFactory.Get(totalRevenue) switch
        {
            Tier2SalesManagerCommissionStrategy => ToPercent(
                CommissionConstants.Tier2SalesManagerMultiplier
            ),
            Tier1SalesManagerCommissionStrategy => ToPercent(
                CommissionConstants.Tier1SalesManagerMultiplier
            ),
            _ => ToPercent(CommissionConstants.BaseSalesManagerMultiplier),
        };
    }

    private static decimal ToPercent(decimal multiplier) => multiplier * 100m;
}
