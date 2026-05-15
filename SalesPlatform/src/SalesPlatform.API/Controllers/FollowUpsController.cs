using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Extensions;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FollowUpsController(IDispatcher dispatcher) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateFollowUpRequest request,
            CancellationToken cancellationToken
        )
        {
            var command = new CreateFollowUpCommand(
                request.LeadId,
                request.AssignedTo,
                request.DueAt,
                request.Notes
            );

            var id = await dispatcher.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<FollowUpDto>> GetById(
            long id,
            CancellationToken cancellationToken
        )
        {
            var followUp = await dispatcher.Send(new GetFollowUpByIdQuery(id), cancellationToken);
            return Ok(followUp);
        }

        [HttpGet("lead/{leadId:long}")]
        public async Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetByLead(
            long leadId,
            [FromQuery] PagedRequest pagedRequest,
            CancellationToken cancellationToken
        )
        {
            var list = await dispatcher.Send(
                new GetFollowUpsByLeadIdQuery(
                    leadId,
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize()
                ),
                cancellationToken
            );
            Response.AddPaginationHeaders(list);
            return Ok(list.Items);
        }

        [HttpGet("pending/{employeeId:long}")]
        public async Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetPendingByEmployee(
            long employeeId,
            [FromQuery] PagedRequest pagedRequest,
            [FromQuery] bool excludeDueToday,
            [FromQuery] string? timeZone,
            CancellationToken cancellationToken
        )
        {
            var list = await dispatcher.Send(
                new GetPendingFollowUpsByEmployeeQuery(
                    employeeId,
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    excludeDueToday,
                    timeZone
                ),
                cancellationToken
            );
            Response.AddPaginationHeaders(list);
            return Ok(list.Items);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> Update(
            long id,
            [FromBody] UpdateFollowUpRequest request,
            CancellationToken cancellationToken
        )
        {
            await dispatcher.Send(
                new UpdateFollowUpCommand(id, request.DueAt, request.Notes),
                cancellationToken
            );
            return NoContent();
        }

        [HttpPatch("{id:long}/complete")]
        public async Task<IActionResult> Complete(
            long id,
            [FromBody] MarkFollowUpCompletedRequest request,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new MarkFollowUpCompletedCommand(
                    id,
                    request.CompletedAt,
                    request.Result,
                    request.NewFollowUpDueAt,
                    request.NewFollowUpNotes
                ),
                cancellationToken
            );

            return Ok(result);
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new SoftDeleteFollowUpCommand(id), cancellationToken);
            return NoContent();
        }

        [HttpGet("today")]
        public async Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetFollowUpsDueToday(
            [FromQuery] PagedRequest pagedRequest,
            [FromQuery] long employeeId,
            [FromQuery] DateTime? timestamp,
            [FromQuery] string? timeZone,
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetFollowUpsDueTodayQuery(
                    timestamp ?? DateTime.UtcNow,
                    pagedRequest.GetNormalizedPage(),
                    pagedRequest.GetNormalizedPageSize(),
                    employeeId,
                    timeZone
                ),
                cancellationToken
            );

            Response.AddPaginationHeaders(result);

            return Ok(result.Items);
        }
    }
}
