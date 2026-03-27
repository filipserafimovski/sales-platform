using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            [FromBody] CreateFollowUpCommand command,
            CancellationToken cancellationToken
        )
        {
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
            CancellationToken cancellationToken
        )
        {
            var list = await dispatcher.Send(
                new GetFollowUpsByLeadIdQuery(leadId),
                cancellationToken
            );

            return Ok(list);
        }

        [HttpGet("pending/{employeeId:long}")]
        public async Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetPendingByEmployee(
            long employeeId,
            CancellationToken cancellationToken
        )
        {
            var list = await dispatcher.Send(
                new GetPendingFollowUpsByEmployeeQuery(employeeId),
                cancellationToken
            );

            return Ok(list);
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
            await dispatcher.Send(
                new MarkFollowUpCompletedCommand(
                    id,
                    request.CompletedAt,
                    request.Result,
                    request.NewFollowUpDueAt,
                    request.NewFollowUpNotes
                ),
                cancellationToken
            );

            return NoContent();
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        {
            await dispatcher.Send(new DeleteFollowUpCommand(id), cancellationToken);
            return NoContent();
        }

        [HttpGet("today")]
        public async Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetFollowUpsDueToday(
            CancellationToken cancellationToken
        )
        {
            var result = await dispatcher.Send(
                new GetFollowUpsDueTodayQuery(DateTime.UtcNow),
                cancellationToken
            );
            return Ok(result);
        }
    }
}
