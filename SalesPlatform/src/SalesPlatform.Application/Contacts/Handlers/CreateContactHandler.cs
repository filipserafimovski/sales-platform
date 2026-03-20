using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class CreateContactHandler(
        ILogger<CreateContactHandler> logger,
        ICurrentUser currentUser,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    ) : ICommandHandler<CreateContactCommand, long>
    {
        public async Task<long> Handle(
            CreateContactCommand command,
            CancellationToken cancellationToken
        )
        {
            var existing = await contactRepo.GetByEmail(command.Email, cancellationToken);
            if (existing != null)
            {
                throw new InvalidOperationException($"Contact {command.Email} already exists");
            }

            var company = await HandlerHelpers.GetOrCreateCompany(
                companyRepo,
                command.CompanyName,
                command.CompanyIndustry,
                cancellationToken
            );

            ContactValidator.Validate(command.Name, command.Email);

            var contact = new Contact
            {
                CompanyId = company.Id,
                Name = command.Name,
                Email = command.Email,
                Phone = command.Phone,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUser.EmployeeId,
            };

            try
            {
                var contactId = await contactRepo.Create(contact, cancellationToken);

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
