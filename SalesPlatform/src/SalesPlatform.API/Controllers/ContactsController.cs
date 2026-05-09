using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Contacts.Queries;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ContactsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new CreateContactCommand(
            request.CompanyName,
            request.CompanyIndustry,
            request.Name,
            request.Email,
            request.Phone,
            request.CompanyCustomIndustryName
        );

        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var contact = await dispatcher.Send(new GetContactByIdQuery(id), cancellationToken);
        return Ok(contact);
    }

    [HttpGet("company/{companyId:long}")]
    public async Task<IActionResult> GetByCompanyId(
        long companyId,
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var contacts = await dispatcher.Send(
            new GetContactsByCompanyIdQuery(
                companyId,
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(contacts);

        return Ok(contacts.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetSoftDeleted(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var contacts = await dispatcher.Send(
            new GetSoftDeletedContactsQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(contacts);

        return Ok(contacts.Items);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateContactRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(
            new UpdateContactCommand(
                id,
                request.Name,
                request.Email,
                request.Phone,
                request.LastContactedOn
            ),
            cancellationToken
        );

        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new SoftDeleteContactCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new RestoreContactCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}/hard")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteContactCommand(id), cancellationToken);
        return NoContent();
    }
}
