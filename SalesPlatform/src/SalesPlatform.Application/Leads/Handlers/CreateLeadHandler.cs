using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class CreateLeadHandler(
        ILogger<CreateLeadHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<CreateLeadCommand, long>
    {
        public async Task<long> Handle(
            CreateLeadCommand command,
            CancellationToken cancellationToken
        )
        {
            LeadGuards.EnsureCanCreate(currentUser);

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var assignedSalesRepId = await ResolveAssignedSalesRepId(
                    command,
                    cancellationToken
                );
                var contact = await GetOrCreateContact(command, cancellationToken);

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contact.Id,
                    companyId: contact.CompanyId,
                    isContactBlocked: repository.NoCallList.IsContactBlocked,
                    isCompanyBlocked: repository.NoCallList.IsCompanyBlocked,
                    cancellationToken
                );

                var lead = new Lead
                {
                    ContactId = contact.Id,
                    SalesRepId = assignedSalesRepId,
                    CreatedAt = DateTime.UtcNow,
                    Status = command.Status,
                };

                try
                {
                    await repository.NoCallList.AddContactEntry(
                        contact.Id,
                        reason: "Lead created",
                        createdBy: currentUser.EmployeeId,
                        cancellationToken
                    );
                }
                catch (ContactAlreadyBlockedException ex)
                {
                    throw new InvalidOperationException(ex.Message);
                }

                var leadId = await repository.Leads.Create(lead, cancellationToken);
                logger.LogInformation(
                    "Lead {LeadId} created for contact {ContactId} by employee {EmployeeId}",
                    leadId,
                    contact.Id,
                    currentUser.EmployeeId
                );

                await unitOfWork.CommitAsync(cancellationToken);

                return leadId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateLead failed for email {Email}", command.Email);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }

        private async Task<long> ResolveAssignedSalesRepId(
            CreateLeadCommand command,
            CancellationToken cancellationToken
        )
        {
            if (currentUser.Role == EmployeeRole.SalesRep)
            {
                if (
                    command.SalesRepId.HasValue
                    && command.SalesRepId.Value != currentUser.EmployeeId
                )
                {
                    throw new ForbiddenException("You cannot assign leads to another sales rep.");
                }

                return currentUser.EmployeeId;
            }

            if (!command.SalesRepId.HasValue)
            {
                throw new BusinessRuleException("Lead creation requires an assigned sales rep.");
            }

            var salesRep = await repository.Employees.GetById(
                command.SalesRepId.Value,
                cancellationToken
            );
            if (salesRep == null)
            {
                throw new NotFoundException(
                    $"SalesRep with Id = {command.SalesRepId.Value} not found"
                );
            }

            if (salesRep.Role != EmployeeRole.SalesRep)
            {
                throw new BusinessRuleException("Assigned employee must be a sales rep.");
            }

            return salesRep.Id;
        }

        private async Task<Contact> GetOrCreateContact(
            CreateLeadCommand createLeadCommand,
            CancellationToken cancellationToken
        )
        {
            var contactDto = await repository.Contacts.GetByEmail(
                createLeadCommand.Email,
                cancellationToken
            );
            if (contactDto != null)
            {
                logger.LogInformation(
                    "Reusing existing contact {ContactId} for email {ContactEmail}",
                    contactDto.Id,
                    createLeadCommand.Email
                );

                await repository.Contacts.UpdateLastContactedOn(
                    contactDto.Id,
                    DateTime.UtcNow,
                    cancellationToken
                );

                return new Contact()
                {
                    Id = contactDto.Id,
                    Name = contactDto.Name,
                    Email = contactDto.Email,
                    Phone = contactDto.Phone,
                    CompanyId = contactDto.CompanyId,
                };
            }

            var company = await HandlerHelpers.GetOrCreateCompany(
                repository,
                createLeadCommand.CompanyName,
                createLeadCommand.CompanyIndustry,
                cancellationToken
            );

            var newContact = new Contact()
            {
                CompanyId = company.Id,
                Name = createLeadCommand.Name,
                Email = createLeadCommand.Email,
                Phone = createLeadCommand.Phone,
                CreatedBy = currentUser.EmployeeId,
                LastContactedOn = DateTime.UtcNow,
            };

            newContact.Id = await repository.Contacts.Create(newContact, cancellationToken);
            logger.LogInformation(
                "Created new contact {ContactId} for email {ContactEmail}",
                newContact.Id,
                newContact.Email
            );

            return newContact;
        }
    }
}
