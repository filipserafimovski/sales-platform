using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Commission;
using SalesPlatform.Domain.Commission.SalesManager;
using SalesPlatform.Domain.Commission.SalesRep;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetCommissionPreviewHandler(
    ILogger<GetCommissionPreviewHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    BusinessPolicyOptions businessPolicy
) : IQueryHandler<GetCommissionPreviewQuery, CommissionPreview>
{
    public GetCommissionPreviewHandler(
        ILogger<GetCommissionPreviewHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    )
        : this(logger, currentUser, repository, BusinessPolicyOptions.FromEnvironment()) { }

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

        var (start, end) = GetCurrentMonthRange();
        var preview = await BuildPreview(employee, start, end, cancellationToken);

        logger.LogInformation(
            "Commission preview for employee {TargetEmployeeId} fetched by employee {EmployeeId}",
            query.EmployeeId,
            currentUser.EmployeeId
        );

        return preview;
    }

    private async Task<CommissionPreview> BuildPreview(
        Employee employee,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        return employee.Role switch
        {
            EmployeeRole.SalesRep => await BuildSalesRepPreview(
                employee.Id,
                start,
                end,
                cancellationToken
            ),
            EmployeeRole.SalesManager => await BuildSalesManagerPreview(
                employee.Id,
                start,
                end,
                cancellationToken
            ),
            _ => throw new InvalidOperationException(
                "User role not supported for commission preview."
            ),
        };
    }

    private async Task<CommissionPreview> BuildSalesRepPreview(
        long employeeId,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        var totalRevenue = await GetSalesRepRevenue(start, end, employeeId, cancellationToken);
        var strategy = SalesRepCommissionStrategyFactory.Get(
            totalRevenue,
            businessPolicy.CommissionPolicy
        );
        var tier = GetSalesRepTier(strategy, businessPolicy.CommissionPolicy);

        return CreatePreview(totalRevenue, strategy.Calculate(totalRevenue), tier);
    }

    private async Task<CommissionPreview> BuildSalesManagerPreview(
        long employeeId,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        var totalRevenue = await GetSalesManagerRevenue(start, end, employeeId, cancellationToken);
        var strategy = SalesManagerCommissionStrategyFactory.Get(
            totalRevenue,
            businessPolicy.CommissionPolicy
        );
        var tier = GetSalesManagerTier(strategy, businessPolicy.CommissionPolicy);

        return CreatePreview(totalRevenue, strategy.Calculate(totalRevenue), tier);
    }

    private static (DateTime Start, DateTime End) GetCurrentMonthRange()
    {
        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1);

        return (start, start.AddMonths(1));
    }

    private static CommissionPreview CreatePreview(
        decimal totalRevenue,
        decimal commission,
        CommissionTier tier
    )
    {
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

    private static CommissionTier GetSalesRepTier(
        ISalesRepCommissionStrategy strategy,
        CommissionPolicy policy
    )
    {
        return strategy switch
        {
            Tier2SalesRepCommissionStrategy => new CommissionTier(
                policy.Tier2SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier2SalesRepMultiplier),
                null,
                null
            ),

            Tier1SalesRepCommissionStrategy => new CommissionTier(
                policy.Tier1SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier1SalesRepMultiplier),
                policy.Tier2SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier2SalesRepMultiplier)
            ),

            _ => new CommissionTier(
                0m,
                CommissionConstants.MultiplierToPercent(policy.BaseSalesRepMultiplier),
                policy.Tier1SalesRepThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier1SalesRepMultiplier)
            ),
        };
    }

    private static CommissionTier GetSalesManagerTier(
        ISalesManagerCommissionStrategy strategy,
        CommissionPolicy policy
    )
    {
        return strategy switch
        {
            Tier2SalesManagerCommissionStrategy => new CommissionTier(
                policy.Tier2SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier2SalesManagerMultiplier),
                null,
                null
            ),

            Tier1SalesManagerCommissionStrategy => new CommissionTier(
                policy.Tier1SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier1SalesManagerMultiplier),
                policy.Tier2SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier2SalesManagerMultiplier)
            ),

            _ => new CommissionTier(
                0m,
                CommissionConstants.MultiplierToPercent(policy.BaseSalesManagerMultiplier),
                policy.Tier1SalesManagerThreshold,
                CommissionConstants.MultiplierToPercent(policy.Tier1SalesManagerMultiplier)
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
