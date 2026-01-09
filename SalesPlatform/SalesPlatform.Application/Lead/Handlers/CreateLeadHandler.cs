using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class CreateLeadHandler(
        ICurrentUser currentUser, 
        ILeadRepository leadRepo,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _leadRepo = leadRepo;
        private readonly IContactRepository _contactRepo = contactRepo;
        private readonly ICompanyRepository _companyRepo = companyRepo;

        public async Task<long> Handle(CreateLeadCommand command)
        {
            LeadGuards.EnsureCanCreate(_currentUser);

            var contactId = await GetOrCreateContact(command);

            var lead = new Entities.Lead
            {
                ContactId = contactId,
                SalesRepId = command.SalesRepId,
                Status = command.Status,
                CreatedAt = DateTime.UtcNow
            };

            return await _leadRepo.Create(lead);
        }

        private async Task<long> GetOrCreateContact(
            CreateLeadCommand createLeadCommand
        )
        {
            var contact = await _contactRepo.GetByEmail(createLeadCommand.Email);
            if (contact != null)
            {
                return contact.Id;
            }

            var companyId = await HandlerHelpers.GetOrCreateCompany(
                _companyRepo,
                createLeadCommand.CompanyName,
                createLeadCommand.CompanyIndustry
            );

            return await _contactRepo.Create(
                new Entities.Contact()
                {
                    CompanyId = companyId,
                    Name = createLeadCommand.Name,
                    Email = createLeadCommand.Email,
                    Phone = createLeadCommand.Phone,
                    CreatedBy = _currentUser.EmployeeId
                }
            );
        }
    }
}
