using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Leads.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LeadsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateLeadCommand command,
        CancellationToken cancellationToken
    )
    {
        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var lead = await dispatcher.Send(new GetLeadByIdQuery(id), cancellationToken);
        return Ok(lead);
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
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new DeleteLeadCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("by-contact/{contactId:long}")]
    public async Task<IActionResult> GetByContact(
        long contactId,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetLeadsByContactIdQuery(contactId),
            cancellationToken
        );
        return Ok(leads);
    }

    [HttpGet("by-salesrep/{employeeId:long}")]
    public async Task<IActionResult> GetBySalesRep(
        long employeeId,
        CancellationToken cancellationToken
    )
    {
        var leads = await dispatcher.Send(
            new GetLeadsBySalesRepIdQuery(employeeId),
            cancellationToken
        );
        return Ok(leads);
    }
}
