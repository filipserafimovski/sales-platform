using SalesPlatform.Domain.Validation;
using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class CreateContactHandler(
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    )
    {
        private readonly IContactRepository _contactRepo = contactRepo;
        private readonly ICompanyRepository _companyRepo = companyRepo;

        public async Task<long> Handle(CreateContactCommand command)
        {
            var companyId = await HandlerHelpers.GetOrCreateCompany(
                _companyRepo,
                command.CompanyName,
                command.CompanyIndustry
            );

            ContactValidator.Validate(
                command.Name,
                command.Email
            );

            var contact = new Entities.Contact
            {
                CompanyId = companyId,
                Name = command.Name,
                Email = command.Email,
                Phone = command.Phone,
                CreatedAt = DateTime.UtcNow
            };

            return await _contactRepo.Create(contact);
        }
    }
}
