using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Queries;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LeadsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateLeadRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new CreateLeadCommand(
            request.Name,
            request.Email,
            request.Phone,
            request.CompanyName,
            request.CompanyIndustry,
            request.InitialFollowUpDueAt,
            request.InitialFollowUpNotes,
            request.Status,
            request.SalesRepId,
            request.CompanyCustomIndustryName
        );

        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var lead = await dispatcher.Send(new GetLeadByIdQuery(id), cancellationToken);
        return Ok(lead);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetSoftDeleted(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetSoftDeletedLeadsQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(leads);

        return Ok(leads.Items);
    }

    [HttpPut("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(
        [FromRoute] long id,
        [FromBody] UpdateLeadStatusRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(new UpdateLeadStatusCommand(id, request.Status), cancellationToken);
        return Ok();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new SoftDeleteLeadCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new RestoreLeadCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}/hard")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteLeadCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("by-contact/{contactId:long}")]
    public async Task<IActionResult> GetByContact(
        long contactId,
        [FromQuery] PagedRequest pagedRequest,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetLeadsByContactIdQuery(
                contactId,
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(leads);

        return Ok(leads.Items);
    }

    [HttpGet("by-contact/{contactId:long}/history")]
    public async Task<IActionResult> GetContactHistory(
        long contactId,
        [FromQuery] PagedRequest pagedRequest,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetContactLeadHistoryQuery(
                contactId,
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(leads);

        return Ok(leads.Items);
    }

    [HttpGet("by-salesrep/{employeeId:long}")]
    public async Task<IActionResult> GetBySalesRep(
        long employeeId,
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetLeadsBySalesRepIdQuery(
                employeeId,
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(leads);

        return Ok(leads.Items);
    }
}
