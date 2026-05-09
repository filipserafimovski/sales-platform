using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController(IDispatcher dispatcher) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateOrderRequest request,
            CancellationToken cancellationToken
        )
        {
            var command = new CreateOrderCommand(request.LeadId);
            var id = await dispatcher.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(
            [FromQuery] PagedRequest pagedRequest,
            [FromQuery] long? salesRepId,
            [FromQuery] long? managerId,
            [FromQuery] long? leadId,
            [FromQuery] string? search,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetAllOrdersQuery(
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    salesRepId,
                    managerId,
                    leadId,
                    string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    pagedRequest.GetNormalizedSortBy(),
                    pagedRequest.GetNormalizedSortDirection()
                ),
                cancellationToken
            );
            Response.AddPaginationHeaders(result);
            return Ok(result.Items);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<OrderDto>> GetById(
            long id,
            CancellationToken cancellationToken
        )
        {
            var order = await dispatcher.Send(new GetOrderByIdQuery(id), cancellationToken);
            return Ok(order);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("deleted")]
        public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetSoftDeleted(
            [FromQuery] PagedRequest pagedRequest,
            [FromQuery] string? search,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetSoftDeletedOrdersQuery(
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    pagedRequest.GetNormalizedSortBy(),
                    pagedRequest.GetNormalizedSortDirection()
                ),
                cancellationToken
            );

            Response.AddPaginationHeaders(result);

            return Ok(result.Items);
        }

        [HttpGet("company/{companyId:long}")]
        public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetByCompany(
            long companyId,
            [FromQuery] PagedRequest pagedRequest,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetOrdersByCompanyIdQuery(
                    companyId,
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    pagedRequest.GetNormalizedSortBy(),
                    pagedRequest.GetNormalizedSortDirection()
                ),
                cancellationToken
            );

            Response.AddPaginationHeaders(result);

            return Ok(result.Items);
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new SoftDeleteOrderCommand(id), cancellationToken);
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:long}/restore")]
        public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new RestoreOrderCommand(id), cancellationToken);
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:long}/hard")]
        public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new HardDeleteOrderCommand(id), cancellationToken);
            return NoContent();
        }

        [HttpPatch("{id:long}/lock")]
        public async Task<IActionResult> UpdateLockState(
            long id,
            [FromBody] UpdateOrderLockRequest request,
            CancellationToken cancellationToken
        )
        {
            await dispatcher.Send(
                new UpdateOrderLockCommand(id, request.IsLocked),
                cancellationToken
            );
            return NoContent();
        }

        public sealed record UpdateOrderLockRequest(bool IsLocked);
    }
}
