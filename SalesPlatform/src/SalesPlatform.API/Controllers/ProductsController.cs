using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Products.Queries;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController(IDispatcher dispatcher) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new CreateProductCommand(request.Name, request.Description, request.Price);

        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var product = await dispatcher.Send(new GetProductByIdQuery(id), cancellationToken);
        return Ok(product);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var products = await dispatcher.Send(
            new GetAllProductsQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(products);

        return Ok(products.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetSoftDeleted(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var products = await dispatcher.Send(
            new GetSoftDeletedProductsQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(products);

        return Ok(products.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(
            new UpdateProductCommand(id, request.Name, request.Description, request.Price),
            cancellationToken
        );

        return NoContent();
    }

    [Authorize(Roles = "Admin,SalesManager")]
    [HttpPatch("{id:long}/pitch")]
    public async Task<IActionResult> UpdatePitch(
        long id,
        [FromBody] UpdateProductPitchRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(new UpdateProductPitchCommand(id, request.Pitch), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new SoftDeleteProductCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new RestoreProductCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}/hard")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteProductCommand(id), cancellationToken);
        return NoContent();
    }
}
