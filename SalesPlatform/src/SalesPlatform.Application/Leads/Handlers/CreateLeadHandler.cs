using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class CreateLeadHandler(
        ILogger<CreateLeadHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        ILeadRepository leadRepo,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo,
        INoCallListRepository nclRepo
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
                var contact = await GetOrCreateContact(command, cancellationToken);

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contact.Id,
                    companyId: contact.CompanyId,
                    isContactBlocked: nclRepo.IsContactBlocked,
                    isCompanyBlocked: nclRepo.IsCompanyBlocked,
                    cancellationToken
                );

                var lead = new Lead
                {
                    ContactId = contact.Id,
                    SalesRepId = currentUser.EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                    Status = command.Status,
                };

                try
                {
                    await nclRepo.AddContactEntry(
                        contact.Id,
                        reason: "Lead created",
                        createdBy: currentUser.EmployeeId,
                        cancellationToken
                    );
                }
                catch (ContactAlreadyHandledException ex)
                {
                    throw new InvalidOperationException(ex.Message);
                }

                var leadId = await leadRepo.Create(lead, cancellationToken);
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

        private async Task<Contact> GetOrCreateContact(
            CreateLeadCommand createLeadCommand,
            CancellationToken cancellationToken
        )
        {
            var contactDto = await contactRepo.GetByEmail(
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

                await contactRepo.UpdateLastContactedOn(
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
                companyRepo,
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

            newContact.Id = await contactRepo.Create(newContact, cancellationToken);
            logger.LogInformation(
                "Created new contact {ContactId} for email {ContactEmail}",
                newContact.Id,
                newContact.Email
            );

            return newContact;
        }
    }
}
