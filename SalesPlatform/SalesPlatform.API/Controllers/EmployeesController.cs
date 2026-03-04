using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Employee.Handlers;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class EmployeesController(
    CreateEmployeeHandler createHandler,
    GetEmployeeByIdHandler getByIdHandler,
    GetAllEmployeesHandler getAllHandler,
    DeleteEmployeeHandler deleteHandler
) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeCommand command
    )
    {
        var id = await createHandler.Handle(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var employee = await getByIdHandler.Handle(new GetEmployeeByIdQuery(id));
        if (employee == null)
        {
            return NotFound();
        }
        
        return Ok(employee);
    }

    [Authorize(Roles = "Admin, SalesManager")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var employees = await getAllHandler.Handle(new GetAllEmployeesQuery());
        return Ok(employees);
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await deleteHandler.Handle(new DeleteEmployeeCommand(id));
        return NoContent();
    }
}