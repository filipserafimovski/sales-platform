using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class CreateLeadHandler(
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
                var contactId = await GetOrCreateContact(command);

                var contact = await contactRepo.GetById(contactId)
                              ?? throw new InvalidOperationException("Contact not found");

                var companyId = contact.CompanyId;

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contactId,
                    companyId: companyId,
                    isContactBlocked: nclRepo.IsContactBlocked,
                    isCompanyBlocked: nclRepo.IsCompanyBlocked
                );

                var lead = new Entities.Lead
                {
                    ContactId = contactId,
                    SalesRepId = currentUser.EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                };

                await nclRepo.AddContactEntry(
                    contactId,
                    reason: "Lead created",
                    createdBy: currentUser.EmployeeId
                );

                var leadId = await leadRepo.Create(lead);

                await unitOfWork.CommitAsync();

                return leadId;
            }
            catch
            {
                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private async Task<long> GetOrCreateContact(
            CreateLeadCommand createLeadCommand
        )
        {
            var contact = await contactRepo.GetByEmail(createLeadCommand.Email);
            if (contact != null)
            {
                return contact.Id;
            }

            var companyId = await HandlerHelpers.GetOrCreateCompany(
                companyRepo,
                createLeadCommand.CompanyName,
                createLeadCommand.CompanyIndustry
            );

            return await contactRepo.Create(
                new Entities.Contact()
                {
                    CompanyId = companyId,
                    Name = createLeadCommand.Name,
                    Email = createLeadCommand.Email,
                    Phone = createLeadCommand.Phone,
                    CreatedBy = currentUser.EmployeeId
                }
            );
        }
    }
}
