using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpByIdHandler(
        ILogger<GetFollowUpByIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository repo
    ) : IQueryHandler<GetFollowUpByIdQuery, FollowUp>
    {
        public async Task<FollowUp> Handle(GetFollowUpByIdQuery query)
        {
            var followUp =
                await repo.GetById(query.Id)
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found.");

            FollowUpGuards.EnsureCanView(currentUser, followUp);

            logger.LogInformation(
                "Follow-up {FollowUpId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return followUp;
        }
    }
}
