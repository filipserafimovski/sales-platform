using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LeadsController(
    IDispatcher dispatcher
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateLeadCommand command
    )
    {
        var id = await dispatcher.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var lead = await dispatcher.Send(new GetLeadByIdQuery(id));
        return Ok(lead);
    }

    [HttpPut("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(
        [FromRoute] long id,
        LeadStatus status
    )
    {
        await dispatcher.Send(new UpdateLeadStatusCommand(id, status));
        return Ok();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new DeleteLeadCommand(id));
        return NoContent();
    }

    [HttpGet("by-contact/{contactId:long}")]
    public async Task<IActionResult> GetByContact(long contactId)
    {
        var leads = await dispatcher.Send(
            new GetLeadsByContactIdQuery(contactId)
        );
        
        return Ok(leads);
    }

    [HttpGet("by-salesrep/{employeeId:long}")]
    public async Task<IActionResult> GetBySalesRep(long employeeId)
    {
        var leads = await dispatcher.Send(
            new GetLeadsBySalesRepIdQuery(employeeId)
        );
        
        return Ok(leads);
    }
}