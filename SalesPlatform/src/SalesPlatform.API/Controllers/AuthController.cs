using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Auth.Commands;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var token = await dispatcher.Send(new LoginCommand(request.Email, request.Password));
        return Ok(new { token });
    }
}
