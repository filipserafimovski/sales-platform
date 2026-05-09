using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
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
    public async Task<IActionResult> AddEntry(
        [FromBody] AddNoCallListEntryRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new AddNoCallListEntryCommand(
            request.ContactId,
            request.CompanyId,
            request.Reason
        );

        await dispatcher.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("check-contact/{contactId:long}")]
    public async Task<IActionResult> IsContactBlocked(
        long contactId,
        CancellationToken cancellationToken
    )
    {
        var blocked = await dispatcher.Send(
            new CheckContactNoCallQuery(contactId),
            cancellationToken
        );
        return Ok(blocked);
    }

    [HttpGet("check-company/{companyId:long}")]
    public async Task<IActionResult> IsCompanyBlocked(
        long companyId,
        CancellationToken cancellationToken
    )
    {
        var blocked = await dispatcher.Send(
            new CheckCompanyNoCallQuery(companyId),
            cancellationToken
        );
        return Ok(blocked);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> HardDelete(long id, CancellationToken cancellationToken)
    {
        await dispatcher.Send(new HardDeleteNoCallListEntryCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NoCallListEntryDto>>> GetAll(
        [FromQuery] PagedRequest pagedRequest,
        [FromQuery] string? search,
        CancellationToken cancellationToken
    )
    {
        var list = await dispatcher.Send(
            new GetNoCallListQuery(
                pagedRequest.GetNormalizedPage(),
                pagedRequest.GetNormalizedPageSize(),
                string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                pagedRequest.GetNormalizedSortBy(),
                pagedRequest.GetNormalizedSortDirection()
            ),
            cancellationToken
        );

        Response.AddPaginationHeaders(list);

        return Ok(list.Items);
    }
}
