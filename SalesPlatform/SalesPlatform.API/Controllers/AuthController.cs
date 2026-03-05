using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Auth.Commands;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IDispatcher dispatcher
) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command
    )
    {
        var token = await dispatcher.Send(command);
        return Ok(new { token });
    }
}