using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrderItemsController(
        IDispatcher dispatcher
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateOrderItemCommand command
        )
        {
            var id = await dispatcher.Send(command);

            return CreatedAtAction(
                nameof(GetByOrderId),
                new { orderId = command.OrderId },
                id
            );
        }

        [HttpGet("order/{orderId:long}")]
        public async Task<ActionResult<
            IReadOnlyList<OrderItem>
        >> GetByOrderId(long orderId)
        {
            var result = await dispatcher.Send(
                new GetOrderItemsByOrderIdQuery(orderId)
            );

            return Ok(result);
        }

        [HttpDelete("order/{orderId:long}")]
        public async Task<IActionResult> DeleteByOrderId(long orderId)
        {
            await dispatcher.Send(
                new DeleteOrderItemsByOrderIdCommand(orderId)
            );

            return NoContent();
        }
        
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await dispatcher.Send(new DeleteOrderItemCommand(id));
            return NoContent();
        }
    }
}