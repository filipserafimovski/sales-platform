using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Queries;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    IDispatcher dispatcher
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductCommand command
    )
    {
        var id = await dispatcher.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var product = await dispatcher.Send(new GetProductByIdQuery(id));
        if (product == null)
        {
            return NotFound();
        }
        
        return Ok(product);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await dispatcher.Send(new GetAllProductsQuery());
        return Ok(products);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateProductCommand command
    )
    {
        if (id != command.Id)
        {
            return BadRequest("Route id and body id do not match.");
        }
        
        var product = await dispatcher.Send(new GetProductByIdQuery(id));
        if (product == null)
        {
            return NotFound();
        }
        
        await dispatcher.Send(command);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new DeleteProductCommand(id));
        return NoContent();
    }
}