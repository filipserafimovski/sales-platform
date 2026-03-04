using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Queries;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Application.FollowUp.Handlers;

namespace SalesPlatform.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FollowUpController(
        CreateFollowUpHandler createHandler,
        UpdateFollowUpHandler updateHandler,
        MarkFollowUpCompletedHandler completeHandler,
        DeleteFollowUpHandler deleteHandler,
        GetFollowUpByIdHandler getByIdHandler,
        GetFollowUpsByLeadIdHandler getByLeadHandler,
        GetPendingFollowUpsByEmployeeIdHandler getPendingHandler
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<long>> Create(
            [FromBody] CreateFollowUpCommand command
        )
        {
            var id = await createHandler.Handle(command);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<FollowUp>> GetById(long id)
        {
            var followUp = await getByIdHandler.Handle(new GetFollowUpByIdQuery(id));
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
            var list = await getByLeadHandler.Handle(
                new GetFollowUpsByLeadIdQuery(leadId)
            );
            
            return Ok(list);
        }

        [HttpGet("pending/{employeeId:long}")]
        public async Task<ActionResult<
            IReadOnlyList<FollowUp>
        >> GetPendingByEmployee(long employeeId)
        {
            var list = await getPendingHandler.Handle(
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
            
            var followUp = await getByIdHandler.Handle(new GetFollowUpByIdQuery(id));
            if (followUp == null)
            {
                return NotFound();
            }
            
            await updateHandler.Handle(command);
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
            
            var followUp = await getByIdHandler.Handle(new GetFollowUpByIdQuery(id));
            if (followUp == null)
            {
                return NotFound();
            }
            
            await completeHandler.Handle(command);
            return NoContent();
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            await deleteHandler.Handle(new DeleteFollowUpCommand(id));
            return NoContent();
        }
    }
}