using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Companies.Queries;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CompaniesController(IDispatcher dispatcher) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCompanyRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new CreateCompanyCommand(
            request.Name,
            request.Industry,
            request.CustomIndustryName
        );
        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var company = await dispatcher.Send(new GetCompanyByIdQuery(id), cancellationToken);
        return Ok(company);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var companies = await dispatcher.Send(
            new GetAllCompaniesQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(companies);
        return Ok(companies.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetSoftDeleted(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var companies = await dispatcher.Send(
            new GetSoftDeletedCompaniesQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(companies);
        return Ok(companies.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateCompanyRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(
            new UpdateCompanyCommand(
                id,
                request.Name,
                request.Industry,
                request.CustomIndustryName
            ),
            cancellationToken
        );
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new SoftDeleteCompanyCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new RestoreCompanyCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}/hard")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteCompanyCommand(id), cancellationToken);
        return NoContent();
    }
}
