using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.NoCallList.Handlers;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NoCallListController(
    AddNoCallListEntryHandler addHandler,
    RemoveNoCallListEntryHandler removeHandler,
    CheckContactNoCallHandler checkContactHandler,
    CheckCompanyNoCallHandler checkCompanyHandler
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddEntry(
        [FromBody] AddNoCallListEntryCommand command
    )
    {
        await addHandler.Handle(command);
        return NoContent();
    }

    [HttpGet("check-contact/{contactId:long}")]
    public async Task<IActionResult> IsContactBlocked(long contactId)
    {
        var blocked = await checkContactHandler.Handle(new CheckContactNoCallQuery(contactId));
        return Ok(blocked);
    }

    [HttpGet("check-company/{companyId:long}")]
    public async Task<IActionResult> IsCompanyBlocked(long companyId)
    {
        var blocked = await checkCompanyHandler.Handle(new CheckCompanyNoCallQuery(companyId));
        return Ok(blocked);
    }
    
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await removeHandler.Handle(new RemoveNoCallListEntryCommand(id));
        return NoContent();
    }
}