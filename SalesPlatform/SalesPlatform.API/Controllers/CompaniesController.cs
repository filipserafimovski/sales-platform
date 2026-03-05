using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Application.Company.Commands;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CompaniesController(
    IDispatcher dispatcher
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCompanyCommand command
    )
    {
        var id = await dispatcher.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var company = await dispatcher.Send(new GetCompanyByIdQuery(id));
        if (company == null)
        {
            return NotFound();
        }
        
        return Ok(company);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var companies = await dispatcher.Send(new GetAllCompaniesQuery());
        return Ok(companies);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateCompanyCommand command
    )
    {
        if (id != command.Id)
        {
            return BadRequest("Route id and body id do not match.");
        }
        
        var company = await  dispatcher.Send(new GetCompanyByIdQuery(id));
        if (company == null)
        {
            return NotFound();
        }
        
        await dispatcher.Send(command);
        return NoContent();
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new DeleteCompanyCommand(id));
        return NoContent();
    }
}