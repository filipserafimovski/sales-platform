using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Application.FollowUps.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class GetFollowUpByIdHandler(
        ILogger<GetFollowUpByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetFollowUpByIdQuery, FollowUpDto>
    {
        public async Task<FollowUpDto> Handle(
            GetFollowUpByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var followUp =
                await repository.FollowUps.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found");

            if (
                currentUser.Role != EmployeeRole.SalesManager
                || !await repository.Employees.IsManagedBy(
                    followUp.AssignedTo,
                    currentUser.EmployeeId,
                    cancellationToken
                )
            )
            {
                FollowUpGuards.EnsureCanView(currentUser, followUp);
            }

            logger.LogInformation(
                "Follow-up {FollowUpId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repository.FollowUps.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {query.Id} not found");
        }
    }
}
