using SalesPlatform.Application.Abstractions;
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
    ) : ICommandHandler<CreateContactCommand, long>
    {
        public async Task<long> Handle(CreateContactCommand command)
        {
            var company = await HandlerHelpers.GetOrCreateCompany(
                companyRepo,
                command.CompanyName,
                command.CompanyIndustry
            );

            ContactValidator.Validate(
                command.Name,
                command.Email
            );

            var contact = new Entities.Contact
            {
                CompanyId = company.Id,
                Name = command.Name,
                Email = command.Email,
                Phone = command.Phone,
                CreatedAt = DateTime.UtcNow
            };

            return await contactRepo.Create(contact);
        }
    }
}
