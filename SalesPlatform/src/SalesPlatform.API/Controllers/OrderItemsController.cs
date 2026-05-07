using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.OrderItems.Queries;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrderItemsController(IDispatcher dispatcher) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateOrderItemRequest request,
            CancellationToken cancellationToken
        )
        {
            var command = new CreateOrderItemCommand(
                request.OrderId,
                request.ProductId,
                request.Quantity,
                request.DiscountPercent
            );

            var id = await dispatcher.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetByOrderId), new { orderId = command.OrderId }, id);
        }

        [HttpGet("order/{orderId:long}")]
        public async Task<ActionResult<IReadOnlyList<OrderItem>>> GetByOrderId(
            long orderId,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetOrderItemsByOrderIdQuery(orderId),
                cancellationToken
            );
            return Ok(result);
        }

        [HttpDelete("order/{orderId:long}")]
        public async Task<IActionResult> HardDeleteByOrderId(
            long orderId,
            CancellationToken cancellationToken
        )
        {
            await dispatcher.Send(
                new HardDeleteOrderItemsByOrderIdCommand(orderId),
                cancellationToken
            );
            return NoContent();
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new HardDeleteOrderItemCommand(id), cancellationToken);
            return NoContent();
        }
    }
}
