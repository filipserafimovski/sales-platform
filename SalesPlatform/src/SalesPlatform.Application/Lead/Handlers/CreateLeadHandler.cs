using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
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
        public async Task<long> Handle(CreateLeadCommand command)
        {
            LeadGuards.EnsureCanCreate(currentUser);

            await unitOfWork.BeginTransactionAsync();
            try
            {
                var contact = await GetOrCreateContact(command);

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contact.Id,
                    companyId: contact.CompanyId,
                    isContactBlocked: nclRepo.IsContactBlocked,
                    isCompanyBlocked: nclRepo.IsCompanyBlocked
                );

                var lead = new Entities.Lead
                {
                    ContactId = contact.Id,
                    SalesRepId = currentUser.EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                };

                try
                {
                    await nclRepo.AddContactEntry(
                        contact.Id,
                        reason: "Lead created",
                        createdBy: currentUser.EmployeeId
                    );
                }
                catch (Exception ex)
                    when (ex.Message.StartsWith("Contact is already being handled"))
                {
                    throw;
                }

                var leadId = await leadRepo.Create(lead);
                logger.LogInformation(
                    "Lead {LeadId} created for contact {ContactId} by employee {EmployeeId}",
                    leadId,
                    contact.Id,
                    currentUser.EmployeeId
                );

                await unitOfWork.CommitAsync();

                return leadId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateLead failed for email {Email}", command.Email);

                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private async Task<Entities.Contact> GetOrCreateContact(CreateLeadCommand createLeadCommand)
        {
            var contact = await contactRepo.GetByEmail(createLeadCommand.Email);
            if (contact != null)
            {
                logger.LogInformation(
                    "Reusing existing contact {ContactId} for email {ContactEmail}",
                    contact.Id,
                    createLeadCommand.Email
                );

                return contact;
            }

            var company = await HandlerHelpers.GetOrCreateCompany(
                companyRepo,
                createLeadCommand.CompanyName,
                createLeadCommand.CompanyIndustry
            );

            var newContact = new Entities.Contact()
            {
                CompanyId = company.Id,
                Name = createLeadCommand.Name,
                Email = createLeadCommand.Email,
                Phone = createLeadCommand.Phone,
                CreatedBy = currentUser.EmployeeId,
                LastContactedOn = DateTime.UtcNow,
            };

            newContact.Id = await contactRepo.Create(newContact);
            logger.LogInformation(
                "Created new contact {ContactId} for email {ContactEmail}",
                newContact.Id,
                newContact.Email
            );

            return newContact;
        }
    }
}
