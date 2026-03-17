using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class EmployeesController(IDispatcher dispatcher, IBackgroundJobScheduler scheduler)
    : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeCommand command)
    {
        var id = await dispatcher.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var employee = await dispatcher.Send(new GetEmployeeByIdQuery(id));
        return Ok(employee);
    }

    [Authorize(Roles = "Admin, SalesManager")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var employees = await dispatcher.Send(new GetAllEmployeesQuery());
        return Ok(employees);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new DeactivateEmployeeCommand(id));
        return NoContent();
    }

    [HttpPatch("{id:long}/assign-manager")]
    public async Task<IActionResult> AssignManager(long id, long managerId)
    {
        await dispatcher.Send(new AssignManagerCommand(id, managerId));
        return NoContent();
    }

    [HttpPatch("{id:long}/assign-product")]
    public async Task<IActionResult> AssignProduct(long id, long productId)
    {
        await dispatcher.Send(new AssignProductCommand(id, productId));
        return NoContent();
    }

    [HttpPost("print-employee/{employeeId:long}")]
    public IActionResult PrintEmployee(long employeeId)
    {
        scheduler.Enqueue<PrintEmployeeInfoJob>(job => job.ExecuteAsync(employeeId));
        return Ok($"PrintEmployeeInfoJob for employee {employeeId} enqueued!");
    }
}
