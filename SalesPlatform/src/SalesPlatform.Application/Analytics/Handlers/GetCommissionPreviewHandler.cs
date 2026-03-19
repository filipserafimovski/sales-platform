using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Commission.SalesManager;
using SalesPlatform.Domain.Commission.SalesRep;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetCommissionPreviewHandler(
    ILogger<GetCommissionPreviewHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository analyticsRepo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetCommissionPreviewQuery, CommissionPreview>
{
    public async Task<CommissionPreview> Handle(GetCommissionPreviewQuery query)
    {
        await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
            currentUser,
            query.EmployeeId,
            employeeRepo.IsManagedBy
        );

        var employee =
            await employeeRepo.GetById(query.EmployeeId)
            ?? throw new NotFoundException($"Employee with Id = {query.EmployeeId} not found.");

        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1);
        var end = start.AddMonths(1);

        decimal totalRevenue;
        decimal commission;

        switch (employee.Role)
        {
            case EmployeeRole.SalesRep:
                totalRevenue = await GetSalesRepRevenue(start, end, employee.Id);
                commission = SalesRepCommissionStrategyFactory
                    .Get(totalRevenue)
                    .Calculate(totalRevenue);
                break;
            case EmployeeRole.SalesManager:
                totalRevenue = await GetSalesManagerRevenue(start, end, employee.Id);
                commission = SalesManagerCommissionStrategyFactory
                    .Get(totalRevenue)
                    .Calculate(totalRevenue);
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

        return new CommissionPreview(totalRevenue, commission);
    }

    private async Task<decimal> GetSalesRepRevenue(DateTime start, DateTime end, long employeeId)
    {
        var result = await analyticsRepo.GetRevenueBySalesRep(start, end, employeeId);
        return result.FirstOrDefault()?.Revenue ?? 0m;
    }

    private async Task<decimal> GetSalesManagerRevenue(
        DateTime start,
        DateTime end,
        long employeeId
    )
    {
        var result = await analyticsRepo.GetRevenueBySalesManager(start, end, employeeId);
        return result.FirstOrDefault()?.Revenue ?? 0m;
    }
}
