using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            [FromBody] CreateOrderCommand command,
            CancellationToken cancellationToken
        )
        {
            var id = await dispatcher.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(new GetAllOrdersQuery(), cancellationToken);
            return Ok(result);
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

        [HttpGet("company/{companyId:long}")]
        public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetByCompany(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetOrdersByCompanyIdQuery(companyId),
                cancellationToken
            );
            return Ok(result);
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new DeleteOrderCommand(id), cancellationToken);
            return NoContent();
        }
    }
}
