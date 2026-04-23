using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Auth.Commands;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken
    )
    {
        var token = await dispatcher.Send(
            new LoginCommand(request.Email, request.Password),
            cancellationToken
        );
        return Ok(new { token });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<EmployeeDto>> Me(CancellationToken cancellationToken)
    {
        var employee = await dispatcher.Send(new GetCurrentEmployeeQuery(), cancellationToken);
        return Ok(employee);
    }

    [Authorize]
    [HttpGet("me/team")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> MyTeam(
        [FromQuery] PagedRequest pagedRequest,
        CancellationToken cancellationToken
    )
    {
        var team = await dispatcher.Send(
            new GetCurrentTeamQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(team);
        return Ok(team.Items);
    }
}
