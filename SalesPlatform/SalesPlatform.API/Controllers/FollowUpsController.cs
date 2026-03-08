using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FollowUpsController(
        IDispatcher dispatcher
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateFollowUpCommand command
        )
        {
            var id = await dispatcher.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<FollowUp>> GetById(long id)
        {
            var followUp = await dispatcher.Send(new GetFollowUpByIdQuery(id));
            return Ok(followUp);
        }

        [HttpGet("lead/{leadId:long}")]
        public async Task<ActionResult<
            IReadOnlyList<FollowUp>
        >> GetByLead(long leadId)
        {
            var list = await dispatcher.Send(
                new GetFollowUpsByLeadIdQuery(leadId)
            );
            
            return Ok(list);
        }

        [HttpGet("pending/{employeeId:long}")]
        public async Task<ActionResult<
            IReadOnlyList<FollowUp>
        >> GetPendingByEmployee(long employeeId)
        {
            var list = await dispatcher.Send(
                new GetPendingFollowUpsByEmployeeQuery(employeeId)
            );
            
            return Ok(list);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> Update(
            long id,
            [FromBody] UpdateFollowUpRequest request
        )
        {
            await dispatcher.Send(new UpdateFollowUpCommand(id, request.DueAt, request.Notes));
            return NoContent();
        }

        [HttpPatch("{id:long}/complete")]
        public async Task<IActionResult> Complete(
            long id,
            [FromBody] MarkFollowUpCompletedRequest request
        )
        {
            await dispatcher.Send(new MarkFollowUpCompletedCommand(
                id,
                request.CompletedAt,
                request.Result,
                request.NewFollowUpDueAt,
                request.NewFollowUpNotes
            ));
            
            return NoContent();
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await dispatcher.Send(new DeleteFollowUpCommand(id));
            return NoContent();
        }

        [HttpGet("today")]
        public async Task<ActionResult<IReadOnlyList<FollowUpComposite>>> GetFollowUpsDueToday()
        {
            var result = await dispatcher.Send(new GetFollowUpsDueTodayQuery());
            return Ok(result);
        }
    }
}