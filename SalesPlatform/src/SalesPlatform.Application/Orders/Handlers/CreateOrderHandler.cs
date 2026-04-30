using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class CreateOrderHandler(
        ILogger<CreateOrderHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<CreateOrderCommand, long>
    {
        public async Task<long> Handle(
            CreateOrderCommand command,
            CancellationToken cancellationToken
        )
        {
            var lead =
                await repository.Leads.GetById(command.LeadId, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {command.LeadId} not found");

            if (lead.Status != LeadStatus.Won)
            {
                throw new BusinessRuleException("Orders can only be created for won leads");
            }

            if (await repository.Orders.ExistsForLead(lead.Id, cancellationToken))
            {
                throw new BusinessRuleException(
                    $"Order already created for lead with Id = {lead.Id}"
                );
            }

            OrderGuards.EnsureCanCreate(currentUser, lead.SalesRepId);

            var salesRep =
                await repository.Employees.GetById(lead.SalesRepId, cancellationToken)
                ?? throw new NotFoundException($"SalesRep with Id = {lead.SalesRepId} not found");

            var order = new Order
            {
                LeadId = command.LeadId,
                SalesRepId = lead.SalesRepId,
                OverseenByManagerId = salesRep.ManagerId,
                TotalAmount = 0,
                CreatedAt = DateTime.UtcNow,
            };

            var orderId = await repository.Orders.Create(order, cancellationToken);

            logger.LogInformation(
                "Employee {EmployeeId} successfully created order for Lead {LeadId}",
                currentUser.EmployeeId,
                command.LeadId
            );

            return orderId;
        }
    }
}
