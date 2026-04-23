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
        CommissionTier tier;

        switch (employee.Role)
        {
            case EmployeeRole.SalesRep:
                totalRevenue = await GetSalesRepRevenue(start, end, employee.Id, cancellationToken);
                commission = SalesRepCommissionStrategyFactory
                    .Get(totalRevenue)
                    .Calculate(totalRevenue);
                tier = GetSalesRepTier(totalRevenue);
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
                tier = GetSalesManagerTier(totalRevenue);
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

        return new CommissionPreview(
            totalRevenue,
            commission,
            tier.CurrentRatePercent,
            tier.CurrentThreshold,
            tier.NextThreshold,
            tier.NextRatePercent
        );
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

    private static CommissionTier GetSalesRepTier(decimal totalRevenue)
    {
        return SalesRepCommissionStrategyFactory.Get(totalRevenue) switch
        {
            Tier2SalesRepCommissionStrategy => new CommissionTier(
                CommissionConstants.Tier2SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier2SalesRepMultiplier
                ),
                null,
                null
            ),
            Tier1SalesRepCommissionStrategy => new CommissionTier(
                CommissionConstants.Tier1SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier1SalesRepMultiplier
                ),
                CommissionConstants.Tier2SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(CommissionConstants.Tier2SalesRepMultiplier)
            ),
            _ => new CommissionTier(
                0m,
                CommissionConstants.MultiplierToPercent(CommissionConstants.BaseSalesRepMultiplier),
                CommissionConstants.Tier1SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(CommissionConstants.Tier1SalesRepMultiplier)
            ),
        };
    }

    private static CommissionTier GetSalesManagerTier(decimal totalRevenue)
    {
        return SalesManagerCommissionStrategyFactory.Get(totalRevenue) switch
        {
            Tier2SalesManagerCommissionStrategy => new CommissionTier(
                CommissionConstants.Tier2SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier2SalesManagerMultiplier
                ),
                null,
                null
            ),
            Tier1SalesManagerCommissionStrategy => new CommissionTier(
                CommissionConstants.Tier1SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier1SalesManagerMultiplier
                ),
                CommissionConstants.Tier2SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier2SalesManagerMultiplier
                )
            ),
            _ => new CommissionTier(
                0m,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.BaseSalesManagerMultiplier
                ),
                CommissionConstants.Tier1SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(
                    CommissionConstants.Tier1SalesManagerMultiplier
                )
            ),
        };
    }

    private readonly record struct CommissionTier(
        decimal CurrentThreshold,
        decimal CurrentRatePercent,
        decimal? NextThreshold,
        decimal? NextRatePercent
    );
}
