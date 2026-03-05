using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Order.Queries;
using SalesPlatform.Application.Order.Commands;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController(
        IDispatcher dispatcher
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create([FromBody] CreateOrderCommand command)
        {

            var id = await dispatcher.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<Order>>> GetAll()
        {
            var result = await dispatcher.Send(new GetAllOrdersQuery());
            return Ok(result);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<Order>> GetById(long id)
        {
            var order = await dispatcher.Send(new GetOrderByIdQuery(id));

            if (order == null)
            {
                return NotFound();
            }

            return Ok(order);
        }

        [HttpGet("company/{companyId:long}")]
        public async Task<ActionResult<
            IReadOnlyList<Order>
        >> GetByCompany(long companyId)
        {
            var result = await dispatcher.Send(new GetOrdersByCompanyIdQuery(companyId));

            return Ok(result);
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await dispatcher.Send(new DeleteOrderCommand(id));

            return NoContent();
        }
    }
}