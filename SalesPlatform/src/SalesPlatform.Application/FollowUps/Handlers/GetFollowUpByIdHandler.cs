using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpByIdHandler(
        ILogger<GetFollowUpByIdHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository repo
    ) : IQueryHandler<GetFollowUpByIdQuery, FollowUpDto>
    {
        public async Task<FollowUpDto> Handle(
            GetFollowUpByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var followUp =
                await repo.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found");

            FollowUpGuards.EnsureCanView(currentUser, followUp);

            logger.LogInformation(
                "Follow-up {FollowUpId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repo.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found");
        }
    }
}
