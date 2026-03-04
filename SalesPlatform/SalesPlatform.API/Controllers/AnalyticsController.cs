using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController(
        GetHighestGrossingProductsHandler highestProductsHandler,
        GetRevenueBySalesRepHandler revenueByRepHandler,
        GetRevenueBySalesManagerHandler revenueByManagerHandler,
        GetRevenueByCompanyHandler revenueByCompanyHandler,
        GetRevenueByIndustryHandler revenueByIndustryHandler,
        GetDailyLoggedLeadsHandler dailyLeadsHandler,
        GetMonthlyLoggedLeadsHandler monthlyLeadsHandler,
        GetAverageFollowUpsUntilDecisionHandler averageFollowUpsHandler
    ) : ControllerBase
    {
        [HttpGet("highest-grossing-products")]
        public async Task<ActionResult<
            IReadOnlyList<HighestGrossingProductDto>
        >> GetHighestGrossingProducts(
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

            var result = await highestProductsHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("revenue/sales-rep")]
        public async Task<ActionResult<
            IReadOnlyList<RevenueBySalesRepDto>
        >> GetRevenueBySalesRep(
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

            var result = await revenueByRepHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("revenue/sales-manager")]
        public async Task<ActionResult<
            IReadOnlyList<RevenueBySalesManagerDto>
        >> GetRevenueBySalesManager(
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

            var result = await revenueByManagerHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("revenue/company")]
        public async Task<ActionResult<
            IReadOnlyList<RevenueByCompanyDto>
        >> GetRevenueByCompany(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null
        )
        {
            var query = new GetRevenueByCompanyQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow
            );

            var result = await revenueByCompanyHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("revenue/industry")]
        public async Task<ActionResult<
            IReadOnlyList<RevenueByIndustryDto>
        >> GetRevenueByIndustry(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null
        )
        {
            var query = new GetRevenueByIndustryQuery(
                startDate ?? DateTime.UtcNow.AddMonths(-1),
                endDate ?? DateTime.UtcNow
            );

            var result = await revenueByIndustryHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("leads/daily")]
        public async Task<ActionResult<
            IReadOnlyList<DailyLoggedLeadsDto>
        >> GetDailyLoggedLeads(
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

            var result = await dailyLeadsHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("leads/monthly")]
        public async Task<ActionResult<
            IReadOnlyList<MonthlyLoggedLeadsDto>
        >> GetMonthlyLoggedLeads(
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

            var result = await monthlyLeadsHandler.Handle(query);
            return Ok(result);
        }

        [HttpGet("followups/average-until-decision")]
        public async Task<ActionResult<decimal?>> GetAverageFollowUpsUntilDecision()
        {
            var result = await averageFollowUpsHandler.Handle(
                new GetAverageFollowUpsUntilDecisionQuery()
            );
            
            return Ok(result);
        }
    }
}