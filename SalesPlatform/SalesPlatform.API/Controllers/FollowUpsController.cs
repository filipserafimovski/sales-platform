using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            if (followUp == null)
            {
                return NotFound();
            }
            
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
            [FromBody] UpdateFollowUpCommand command
        )
        {
            if (id != command.Id)
            {
                return BadRequest();
            }
            
            var followUp = await dispatcher.Send(new GetFollowUpByIdQuery(id));
            if (followUp == null)
            {
                return NotFound();
            }
            
            await dispatcher.Send(command);
            return NoContent();
        }

        [HttpPatch("{id:long}/complete")]
        public async Task<IActionResult> Complete(
            long id,
            [FromBody] MarkFollowUpCompletedCommand command
        )
        {
            if (id != command.Id)
            {
                return BadRequest();
            }
            
            var followUp = await dispatcher.Send(new GetFollowUpByIdQuery(id));
            if (followUp == null)
            {
                return NotFound();
            }
            
            await dispatcher.Send(command);
            return NoContent();
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await dispatcher.Send(new DeleteFollowUpCommand(id));
            return NoContent();
        }
    }
}