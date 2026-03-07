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
                var contact = await GetOrCreateContact(command);

                var companyId = contact.CompanyId;

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contact.Id,
                    companyId: companyId,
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

                await unitOfWork.CommitAsync();

                return leadId;
            }
            catch
            {
                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private async Task<Entities.Contact> GetOrCreateContact(
            CreateLeadCommand createLeadCommand
        )
        {
            var contact = await contactRepo.GetByEmail(createLeadCommand.Email);
            if (contact != null)
            {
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
                LastContactedOn = DateTime.Now
            };
            
            await contactRepo.Create(
                newContact
            );
            
            return newContact;
        }
    }
}
