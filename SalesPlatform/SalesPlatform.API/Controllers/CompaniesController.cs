using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Application.Company.Handlers;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CompaniesController(
    CreateCompanyHandler createHandler,
    UpdateCompanyHandler updateHandler,
    GetCompanyByIdHandler getByIdHandler,
    GetAllCompaniesHandler getAllHandler,
    DeleteCompanyHandler deleteHandler
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCompanyCommand command
    )
    {
        var id = await createHandler.Handle(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var company = await getByIdHandler.Handle(new GetCompanyByIdQuery(id));
        if (company == null)
        {
            return NotFound();
        }
        
        return Ok(company);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var companies = await getAllHandler.Handle(new GetAllCompaniesQuery());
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
        
        var company = await  getByIdHandler.Handle(new GetCompanyByIdQuery(id));
        if (company == null)
        {
            return NotFound();
        }
        
        await updateHandler.Handle(command);
        return NoContent();
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await deleteHandler.Handle(new DeleteCompanyCommand(id));
        return NoContent();
    }
}