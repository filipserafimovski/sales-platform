using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NoCallListController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddEntry([FromBody] AddNoCallListEntryCommand command)
    {
        await dispatcher.Send(command);
        return NoContent();
    }

    [HttpGet("check-contact/{contactId:long}")]
    public async Task<IActionResult> IsContactBlocked(long contactId)
    {
        var blocked = await dispatcher.Send(new CheckContactNoCallQuery(contactId));
        return Ok(blocked);
    }

    [HttpGet("check-company/{companyId:long}")]
    public async Task<IActionResult> IsCompanyBlocked(long companyId)
    {
        var blocked = await dispatcher.Send(new CheckCompanyNoCallQuery(companyId));
        return Ok(blocked);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await dispatcher.Send(new RemoveNoCallListEntryCommand(id));
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NoCallListEntryDto>>> GetAll()
    {
        var list = await dispatcher.Send(new GetNoCallListQuery());
        return Ok(list);
    }
}
