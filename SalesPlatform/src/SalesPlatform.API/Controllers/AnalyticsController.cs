using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Jobs;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController(
        IDispatcher dispatcher,
        IBackgroundJobScheduler scheduler,
        IJobMetrics metrics
    ) : ControllerBase
    {
        [HttpGet("highest-grossing-products")]
        public async Task<
            ActionResult<IReadOnlyList<HighestGrossingProduct>>
        > GetHighestGrossingProducts(
            CancellationToken cancellationToken,
            [FromQuery] int limit = 10,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null
        )
        {
            var query = new GetHighestGrossingProductsQuery(
                limit,
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("revenue/sales-rep")]
        public async Task<ActionResult<IReadOnlyList<RevenueBySalesRep>>> GetRevenueBySalesRep(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] long? salesRepId = null
        )
        {
            var query = new GetRevenueBySalesRepQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow,
                salesRepId
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("revenue/sales-manager")]
        public async Task<
            ActionResult<IReadOnlyList<RevenueBySalesManager>>
        > GetRevenueBySalesManager(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] long? managerId = null
        )
        {
            var query = new GetRevenueBySalesManagerQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow,
                managerId
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("revenue/company")]
        public async Task<ActionResult<IReadOnlyList<RevenueByCompany>>> GetRevenueByCompany(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null
        )
        {
            var query = new GetRevenueByCompanyQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("revenue/industry")]
        public async Task<ActionResult<IReadOnlyList<RevenueByIndustry>>> GetRevenueByIndustry(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null
        )
        {
            var query = new GetRevenueByIndustryQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("leads/daily")]
        public async Task<ActionResult<IReadOnlyList<DailyLoggedLeads>>> GetDailyLoggedLeads(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] long? salesRepId = null
        )
        {
            var query = new GetDailyLoggedLeadsQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow,
                salesRepId
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("leads/monthly")]
        public async Task<ActionResult<IReadOnlyList<MonthlyLoggedLeads>>> GetMonthlyLoggedLeads(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] long? salesRepId = null
        )
        {
            var query = new GetMonthlyLoggedLeadsQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-12),
                endDate ?? DateTime.UtcNow,
                salesRepId
            );

            var result = await dispatcher.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("followups/average-until-decision")]
        public async Task<ActionResult<decimal?>> GetAverageFollowUpsUntilDecision(
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetAverageFollowUpsUntilDecisionQuery(),
                cancellationToken
            );
            return Ok(result);
        }

        [HttpGet("commission-preview/{employeeId:long}")]
        public async Task<ActionResult<CommissionPreview>> GetCommissionPreview(
            long employeeId,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetCommissionPreviewQuery(employeeId),
                cancellationToken
            );
            return Ok(result);
        }

        [HttpGet("summary/last-month")]
        public async Task<ActionResult<MonthlySummary>> GetLastMonthSummary(
            CancellationToken cancellationToken
        )
        {
            var now = DateTime.UtcNow;
            var lastMonth = now.AddMonths(-1);

            var result = await dispatcher.Send(
                new GetStoredMonthlySummaryQuery(lastMonth.Year, lastMonth.Month),
                cancellationToken
            );

            return Ok(result);
        }

        [HttpPost("activity-report/{employeeId:long}")]
        public IActionResult GenerateActivityReport(
            long employeeId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate
        )
        {
            scheduler.Enqueue<GenerateActivityReportJob>(job =>
                job.ExecuteAsync(employeeId, startDate, endDate)
            );

            metrics.JobEnqueued();

            return Ok("Activity report generation started.");
        }
    }
}
