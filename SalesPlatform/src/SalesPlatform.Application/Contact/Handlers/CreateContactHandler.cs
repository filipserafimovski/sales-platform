using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class CreateContactHandler(
        ILogger<CreateContactHandler> logger,
        ICurrentUser currentUser,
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

            ContactValidator.Validate(command.Name, command.Email);

            var contact = new Entities.Contact
            {
                CompanyId = company.Id,
                Name = command.Name,
                Email = command.Email,
                Phone = command.Phone,
                CreatedAt = DateTime.UtcNow,
            };

            try
            {
                var contactId = await contactRepo.Create(contact);

                logger.LogInformation(
                    "Contact {ContactId} created by employee {EmployeeId}",
                    contactId,
                    currentUser.EmployeeId
                );

                return contactId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateContact failed for email {ContactEmail}", command.Email);

                throw;
            }
        }
    }
}
