using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ContactsController(
    IDispatcher dispatcher
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateContactCommand command
    )
    {
        var id = await dispatcher.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var contact = await dispatcher.Send(new GetContactByIdQuery(id));
        if (contact == null)
        {
            return NotFound();
        }
        
        return Ok(contact);
    }

    [HttpGet("company/{companyId:long}")]
    public async Task<IActionResult> GetByCompanyId(
        long companyId
    )
    {
        var contacts = await dispatcher.Send(
            new GetContactsByCompanyIdQuery(companyId)
        );
        
        return Ok(contacts);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateContactCommand command
    )
    {
        if (id != command.Id)
        {
            return BadRequest("Route id and body id do not match.");
        }
        
        var contact = await dispatcher.Send(new GetContactByIdQuery(id));
        if (contact == null)
        {
            return NotFound();
        }
        
        await dispatcher.Send(command);
        return NoContent();
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new DeleteContactCommand(id));
        return NoContent();
    }
}