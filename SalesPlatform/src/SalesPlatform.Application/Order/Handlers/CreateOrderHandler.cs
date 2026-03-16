using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Commands;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class CreateOrderHandler(
        ILogger<CreateOrderHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        ILeadRepository leadRepo
    ) : ICommandHandler<CreateOrderCommand, long>
    {
        public async Task<long> Handle(CreateOrderCommand command)
        {
            var lead =
                await leadRepo.GetById(command.LeadId)
                ?? throw new NotFoundException($"Lead with Id = {command.LeadId} not found");

            if (lead.Status != LeadStatus.Won)
            {
                throw new InvalidOperationException("Orders can only be created for won leads");
            }

            if (await orderRepo.ExistsForLead(lead.Id))
            {
                throw new InvalidOperationException(
                    $"Order already created for lead with Id = {lead.Id}"
                );
            }

            OrderGuards.EnsureCanCreate(currentUser, lead.SalesRepId);

            var order = new Entities.Order
            {
                LeadId = command.LeadId,
                SalesRepId = command.SalesRepId,
                TotalAmount = 0,
                CreatedAt = DateTime.UtcNow,
            };

            var orderId = await orderRepo.Create(order);

            logger.LogInformation(
                "Employee {EmployeeId} successfully created order for Lead {LeadId}",
                currentUser.EmployeeId,
                command.LeadId
            );

            return orderId;
        }
    }
}
