using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class CreateContactHandler(
        ILogger<CreateContactHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<CreateContactCommand, long>
    {
        public async Task<long> Handle(
            CreateContactCommand command,
            CancellationToken cancellationToken
        )
        {
            var existing = await repository.Contacts.GetByEmail(command.Email, cancellationToken);
            if (existing != null)
            {
                throw new InvalidOperationException($"Contact {command.Email} already exists");
            }

            var normalizedPhone = ContactValidator.Validate(
                command.Name,
                command.Email,
                command.Phone
            );

            var company = await HandlerHelpers.GetOrCreateCompany(
                repository,
                command.CompanyName,
                command.CompanyIndustry,
                command.CompanyCustomIndustryName,
                cancellationToken
            );

            var contact = new Contact
            {
                CompanyId = company.Id,
                Name = command.Name,
                Email = command.Email,
                Phone = normalizedPhone,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUser.EmployeeId,
            };

            try
            {
                var contactId = await repository.Contacts.Create(contact, cancellationToken);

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
