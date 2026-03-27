using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.API.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class EmployeesController(
    IDispatcher dispatcher,
    IBackgroundJobScheduler scheduler,
    IJobMetrics metrics
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeCommand command,
        CancellationToken cancellationToken
    )
    {
        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var employee = await dispatcher.Send(new GetEmployeeByIdQuery(id), cancellationToken);
        return Ok(employee);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var employees = await dispatcher.Send(new GetAllEmployeesQuery(), cancellationToken);
        return Ok(employees);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new DeactivateEmployeeCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/assign-manager")]
    public async Task<IActionResult> AssignManager(
        long id,
        [FromBody] AssignManagerRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(new AssignManagerCommand(id, request.ManagerId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/assign-product")]
    public async Task<IActionResult> AssignProduct(
        long id,
        [FromBody] AssignProductRequest request,
        CancellationToken cancellationToken
    )
    {
        await dispatcher.Send(new AssignProductCommand(id, request.ProductId), cancellationToken);
        return NoContent();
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

        metrics.JobEnqueued();

        return Ok(
            new
            {
                Message = $"Reassignment job scheduled from {request.FromManagerId} to {request.ToManagerId}",
            }
        );
    }
}
