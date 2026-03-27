using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Auth.Commands;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("login")]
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
}
