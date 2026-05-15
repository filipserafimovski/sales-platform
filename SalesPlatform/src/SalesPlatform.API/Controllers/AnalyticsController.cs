using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using FileSystem = System.IO.File;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController(IDispatcher dispatcher, IJobMetrics metrics) : ControllerBase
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
            [FromQuery] long? salesRepId = null,
            [FromQuery] long? managerId = null
        )
        {
            var query = new GetRevenueBySalesRepQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow,
                salesRepId,
                managerId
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
            [FromQuery] long? salesRepId = null,
            [FromQuery] long? managerId = null
        )
        {
            var query = new GetDailyLoggedLeadsQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow,
                salesRepId,
                managerId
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
            MonthlySummary result;
            try
            {
                result = await dispatcher.Send(
                    new GetStoredMonthlySummaryQuery(lastMonth.Year, lastMonth.Month),
                    cancellationToken
                );
            }
            catch (NotFoundException)
            {
                result = await dispatcher.Send(
                    new GetMonthlySummaryQuery(lastMonth.Year, lastMonth.Month),
                    cancellationToken
                );
            }

            return Ok(result);
        }

        [HttpGet("leaderboard/quarterly")]
        public async Task<
            ActionResult<IReadOnlyList<QuarterlyLeaderboardEntry>>
        > GetQuarterlyLeaderboard(
            CancellationToken cancellationToken,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] int limit = 10
        )
        {
            var result = await dispatcher.Send(
                new GetQuarterlyLeaderboardQuery(startDate, limit),
                cancellationToken
            );

            return Ok(result);
        }

        [HttpPost("activity-report/{employeeId:long}")]
        public async Task<IActionResult> GenerateActivityReport(
            long employeeId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            [FromQuery] string? timeZone,
            CancellationToken cancellationToken
        )
        {
            var reportId = await dispatcher.Send(
                new RequestActivityReportCommand(employeeId, startDate, endDate, timeZone),
                cancellationToken
            );

            metrics.JobEnqueued();

            return Accepted(new { reportId, status = nameof(ActivityReportStatus.Queued) });
        }

        [HttpGet("activity-report/{reportId}")]
        public async Task<IActionResult> GetActivityReport(
            string reportId,
            CancellationToken cancellationToken
        )
        {
            var report = await dispatcher.Send(
                new GetActivityReportByIdQuery(reportId),
                cancellationToken
            );

            return Ok(ToActivityReportResponse(report));
        }

        [HttpGet("activity-report")]
        public async Task<IActionResult> GetMyActivityReports(
            [FromQuery] PagedRequest pagedRequest,
            CancellationToken cancellationToken
        )
        {
            var reports = await dispatcher.Send(
                new GetMyActivityReportsQuery(
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    pagedRequest.GetNormalizedSortBy(),
                    pagedRequest.GetNormalizedSortDirection()
                ),
                cancellationToken
            );

            Response.AddPaginationHeaders(reports);
            return Ok(reports.Items.Select(ToActivityReportResponse));
        }

        [HttpGet("activity-report/{reportId}/file")]
        public async Task<IActionResult> DownloadActivityReport(
            string reportId,
            CancellationToken cancellationToken
        )
        {
            var report = await dispatcher.Send(
                new GetActivityReportByIdQuery(reportId),
                cancellationToken
            );

            if (report.Status != ActivityReportStatus.Completed)
            {
                return Conflict(new { error = "Activity report is not ready yet." });
            }

            if (string.IsNullOrWhiteSpace(report.FilePath) || !FileSystem.Exists(report.FilePath))
            {
                throw new NotFoundException($"Activity report file for {reportId} was not found.");
            }

            var stream = new FileStream(
                report.FilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read
            );
            return File(stream, "text/csv", report.FileName);
        }

        private static object ToActivityReportResponse(ActivityReportRecord report)
        {
            return new
            {
                reportId = report.ReportId,
                employeeId = report.EmployeeId,
                employeeName = report.EmployeeName,
                startDate = report.StartDate,
                endDate = report.EndDate,
                createdAt = report.CreatedAt,
                status = report.Status.ToString(),
                fileName = report.FileName,
                completedAt = report.CompletedAt,
                errorMessage = report.ErrorMessage,
                downloadUrl = report.Status == ActivityReportStatus.Completed
                && !string.IsNullOrWhiteSpace(report.FileName)
                    ? $"/api/analytics/activity-report/{report.ReportId}/file"
                    : null,
            };
        }
    }
}
