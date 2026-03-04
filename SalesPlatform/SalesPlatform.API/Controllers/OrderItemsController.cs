using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Application.OrderItem.Handlers;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrderItemsController(
        CreateOrderItemHandler createHandler,
        GetOrderItemsByOrderIdHandler getByOrderHandler,
        DeleteOrderItemsByOrderIdHandler deleteByOrderHandler
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateOrderItemCommand command
        )
        {
            var id = await createHandler.Handle(command);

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
            var result = await getByOrderHandler.Handle(
                new GetOrderItemsByOrderIdQuery(orderId)
            );

            return Ok(result);
        }

        [HttpDelete("order/{orderId:long}")]
        public async Task<IActionResult> DeleteByOrderId(long orderId)
        {
            await deleteByOrderHandler.Handle(
                new DeleteOrderItemsByOrderIdCommand(orderId)
            );

            return NoContent();
        }
    }
}