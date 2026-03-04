using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Product.Queries;
using SalesPlatform.Application.Product.Commands;
using SalesPlatform.Application.Product.Handlers;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    CreateProductHandler createHandler,
    UpdateProductHandler updateHandler,
    DeleteProductHandler deleteHandler,
    GetProductByIdHandler getByIdHandler,
    GetAllProductsHandler getAllHandler
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductCommand command
    )
    {
        var id = await createHandler.Handle(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var product = await getByIdHandler.Handle(new GetProductByIdQuery(id));
        if (product == null) return NotFound();
        return Ok(product);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await getAllHandler.Handle(new GetAllProductsQuery());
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
        
        var product = await getByIdHandler.Handle(new GetProductByIdQuery(id));
        if (product == null)
        {
            return NotFound();
        }
        
        await updateHandler.Handle(command);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await deleteHandler.Handle(new DeleteProductCommand(id));
        return NoContent();
    }
}