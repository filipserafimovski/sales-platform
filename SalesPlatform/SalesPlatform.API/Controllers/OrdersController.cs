using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Order.Queries;
using SalesPlatform.Application.Order.Commands;
using SalesPlatform.Application.Order.Handlers;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController(
        CreateOrderHandler createHandler,
        GetAllOrdersHandler getAllHandler,
        GetOrderByIdHandler getByIdHandler,
        GetOrdersByCompanyIdHandler getByCompanyHandler,
        DeleteOrderHandler deleteHandler
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create([FromBody] CreateOrderCommand command)
        {

            var id = await createHandler.Handle(command);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<Order>>> GetAll()
        {
            var result = await getAllHandler.Handle(new GetAllOrdersQuery());
            return Ok(result);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<Order>> GetById(long id)
        {
            var order = await getByIdHandler.Handle(new GetOrderByIdQuery(id));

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
            var result = await getByCompanyHandler.Handle(new GetOrdersByCompanyIdQuery(companyId));

            return Ok(result);
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await deleteHandler.Handle(new DeleteOrderCommand(id));

            return NoContent();
        }
    }
}