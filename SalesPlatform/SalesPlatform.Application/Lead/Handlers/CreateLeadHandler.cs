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
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly ILeadRepository _leadRepo = leadRepo;
        private readonly IContactRepository _contactRepo = contactRepo;
        private readonly ICompanyRepository _companyRepo = companyRepo;
        private readonly INoCallListRepository _nclRepo = nclRepo;

        public async Task<long> Handle(CreateLeadCommand command)
        {
            LeadGuards.EnsureCanCreate(_currentUser);

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var contactId = await GetOrCreateContact(command);

                var contact = await _contactRepo.GetById(contactId)
                              ?? throw new InvalidOperationException("Contact not found");

                var companyId = contact.CompanyId;

                await NoCallListGuards.EnsureNotBlocked(
                    contactId: contactId,
                    companyId: companyId,
                    isContactBlocked: _nclRepo.IsContactBlocked,
                    isCompanyBlocked: _nclRepo.IsCompanyBlocked
                );

                var lead = new Entities.Lead
                {
                    ContactId = contactId,
                    SalesRepId = _currentUser.EmployeeId,
                    CreatedAt = DateTime.UtcNow,
                };

                await _nclRepo.AddContactEntry(
                    contactId,
                    reason: "Lead created",
                    createdBy: _currentUser.EmployeeId
                );

                var leadId = await _leadRepo.Create(lead);

                await _unitOfWork.CommitAsync();

                return leadId;
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }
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
