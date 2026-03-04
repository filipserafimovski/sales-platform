using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Contact.Handlers;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ContactsController(
    CreateContactHandler createHandler,
    UpdateContactHandler updateHandler,
    GetContactByIdHandler getByIdHandler,
    GetContactsByCompanyIdHandler getByCompanyIdHandler,
    DeleteContactHandler deleteHandler
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateContactCommand command
    )
    {
        var id = await createHandler.Handle(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var contact = await getByIdHandler.Handle(new GetContactByIdQuery(id));
        if (contact == null)
        {
            return NotFound();
        }
        
        return Ok(contact);
    }

    [HttpGet("company/{companyId:long}")]
    public async Task<IActionResult> GetByCompanyId(
        [FromQuery] long companyId
    )
    {
        var contacts = await getByCompanyIdHandler.Handle(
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
        
        var contact = await getByIdHandler.Handle(new GetContactByIdQuery(id));
        if (contact == null)
        {
            return NotFound();
        }
        
        await updateHandler.Handle(command);
        return NoContent();
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await deleteHandler.Handle(new DeleteContactCommand(id));
        return NoContent();
    }
}