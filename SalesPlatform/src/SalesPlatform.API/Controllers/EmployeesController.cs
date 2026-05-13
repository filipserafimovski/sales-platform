using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController(
    IDispatcher dispatcher,
    IBackgroundJobScheduler scheduler,
    IJobMetrics metrics
) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new CreateEmployeeCommand(
            request.Name,
            request.Email,
            request.Password,
            request.Role,
            request.ManagerId,
            request.CurrentProductId
        );

        var id = await dispatcher.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var employee = await dispatcher.Send(new GetEmployeeByIdQuery(id), cancellationToken);
        return Ok(employee);
    }

    [Authorize(Roles = "Admin, SalesManager")]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] EmployeeListRequest request,
        CancellationToken cancellationToken
    )
    {
        var employees = await dispatcher.Send(
            new GetAllEmployeesQuery(
                request.GetNormalizedPage(),
                request.GetNormalizedPageSize(),
                request.GetNormalizedSearch(),
                request.ManagerId,
                request.Role,
                request.GetNormalizedSortBy(),
                request.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(employees);

        return Ok(employees.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetInactive(
        [FromQuery] EmployeeListRequest request,
        CancellationToken cancellationToken
    )
    {
        var employees = await dispatcher.Send(
            new GetInactiveEmployeesQuery(
                request.GetNormalizedPage(),
                request.GetNormalizedPageSize(),
                request.GetNormalizedSearch(),
                request.GetNormalizedSortBy(),
                request.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(employees);

        return Ok(employees.Items);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new DeactivateEmployeeCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:long}/reactivate")]
    public async Task<IActionResult> Reactivate(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new ReactivateEmployeeCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}/hard")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteEmployeeCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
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

    [Authorize(Roles = "Admin, SalesManager")]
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

    [Authorize(Roles = "Admin")]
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
