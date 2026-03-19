using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.API.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class EmployeesController(IDispatcher dispatcher, IBackgroundJobScheduler scheduler)
    : ControllerBase
{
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
    public async Task<IActionResult> AssignManager(long id, [FromBody] AssignManagerRequest request)
    {
        await dispatcher.Send(new AssignManagerCommand(id, request.ManagerId));
        return NoContent();
    }

    [HttpPatch("{id:long}/assign-product")]
    public async Task<IActionResult> AssignProduct(long id, [FromBody] AssignProductRequest request)
    {
        await dispatcher.Send(new AssignProductCommand(id, request.ProductId));
        return NoContent();
    }

    [HttpPost("{employeeId:long}/print")]
    public IActionResult PrintEmployee(long employeeId)
    {
        scheduler.Enqueue<PrintEmployeeInfoJob>(job => job.ExecuteAsync(employeeId));
        return Ok($"PrintEmployeeInfoJob for employee {employeeId} enqueued!");
    }

    [HttpPost("reassign")]
    public IActionResult ReassignEmployees([FromBody] ReassignEmployeesRequest request)
    {
        if (request.FromManagerId == request.ToManagerId)
        {
            return BadRequest("Source and target manager must be different.");
        }

        scheduler.Enqueue<ReassignEmployeesJob>(job =>
            job.ExecuteAsync(request.FromManagerId, request.ToManagerId)
        );

        return Ok(
            new
            {
                Message = $"Reassignment job scheduled from {request.FromManagerId} to {request.ToManagerId}",
            }
        );
    }
}
