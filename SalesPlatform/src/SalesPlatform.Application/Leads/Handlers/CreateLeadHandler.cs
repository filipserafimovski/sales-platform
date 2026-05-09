using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Jobs;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class CreateLeadHandler(
        ILogger<CreateLeadHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository,
        IBackgroundJobScheduler scheduler
    ) : ICommandHandler<CreateLeadCommand, long>
    {
        public async Task<long> Handle(
            CreateLeadCommand command,
            CancellationToken cancellationToken
        )
        {
            LeadGuards.EnsureCanCreate(currentUser);
            EnsureInitialFollowUpIsInFuture(command);
            var normalizedPhone = ContactValidator.Validate(
                command.Name,
                command.Email,
                command.Phone
            );

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var assignedSalesRep = await ResolveAssignedSalesRep(command, cancellationToken);
                var contact = await GetOrCreateContact(command, normalizedPhone, cancellationToken);

                await EnsureContactNotBlocked(contact, cancellationToken);
                await AddLeadCreatedNoCallEntry(contact.Id, cancellationToken);

                var leadId = await CreateLeadWithInitialFollowUp(
                    command,
                    contact.Id,
                    assignedSalesRep.Id,
                    cancellationToken
                );

                logger.LogInformation(
                    "Lead {LeadId} created for contact {ContactId} by employee {EmployeeId}",
                    leadId,
                    contact.Id,
                    currentUser.EmployeeId
                );

                await unitOfWork.CommitAsync(cancellationToken);

                await EnqueueLeadEmailIfEnabled(
                    leadId,
                    contact,
                    assignedSalesRep,
                    command.InitialFollowUpDueAt,
                    cancellationToken
                );

                return leadId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateLead failed for email {Email}", command.Email);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }

        private static void EnsureInitialFollowUpIsInFuture(CreateLeadCommand command)
        {
            if (command.InitialFollowUpDueAt <= DateTime.UtcNow)
            {
                throw new BusinessRuleException(
                    "Initial follow-up must be scheduled in the future."
                );
            }
        }

        private async Task<long> CreateLeadWithInitialFollowUp(
            CreateLeadCommand command,
            long contactId,
            long salesRepId,
            CancellationToken cancellationToken
        )
        {
            var lead = CreateLead(contactId, salesRepId, command.Status);
            var leadId = await repository.Leads.Create(lead, cancellationToken);
            var initialFollowUp = CreateInitialFollowUp(command, leadId, salesRepId);

            await repository.FollowUps.Create(initialFollowUp, cancellationToken);

            return leadId;
        }

        private async Task<Employee> ResolveAssignedSalesRep(
            CreateLeadCommand command,
            CancellationToken cancellationToken
        )
        {
            if (currentUser.Role == EmployeeRole.SalesRep)
            {
                if (
                    command.SalesRepId.HasValue
                    && command.SalesRepId.Value != currentUser.EmployeeId
                )
                {
                    throw new ForbiddenException("You cannot assign leads to another sales rep.");
                }

                return await repository.Employees.GetById(currentUser.EmployeeId, cancellationToken)
                    ?? throw new NotFoundException(
                        $"SalesRep with Id = {currentUser.EmployeeId} not found"
                    );
            }

            if (!command.SalesRepId.HasValue)
            {
                throw new BusinessRuleException("Lead creation requires an assigned sales rep.");
            }

            var salesRep = await repository.Employees.GetById(
                command.SalesRepId.Value,
                cancellationToken
            );
            if (salesRep == null)
            {
                throw new NotFoundException(
                    $"SalesRep with Id = {command.SalesRepId.Value} not found"
                );
            }

            if (salesRep.Role != EmployeeRole.SalesRep)
            {
                throw new BusinessRuleException("Assigned employee must be a sales rep.");
            }

            return salesRep;
        }

        private async Task EnsureContactNotBlocked(
            Contact contact,
            CancellationToken cancellationToken
        )
        {
            await NoCallListGuards.EnsureNotBlocked(
                contactId: contact.Id,
                companyId: contact.CompanyId,
                isContactBlocked: repository.NoCallList.IsContactBlocked,
                isCompanyBlocked: repository.NoCallList.IsCompanyBlocked,
                cancellationToken
            );
        }

        private async Task AddLeadCreatedNoCallEntry(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            try
            {
                await repository.NoCallList.AddContactEntry(
                    contactId,
                    reason: "Lead created",
                    createdBy: currentUser.EmployeeId,
                    cancellationToken
                );
            }
            catch (EntityAlreadyBlockedException ex)
            {
                throw new InvalidOperationException(ex.Message);
            }
        }

        private async Task<Contact> GetOrCreateContact(
            CreateLeadCommand createLeadCommand,
            string? normalizedPhone,
            CancellationToken cancellationToken
        )
        {
            var contactDto = await repository.Contacts.GetByEmail(
                createLeadCommand.Email,
                cancellationToken
            );
            if (contactDto != null)
            {
                logger.LogInformation(
                    "Reusing existing contact {ContactId} for email {ContactEmail}",
                    contactDto.Id,
                    createLeadCommand.Email
                );

                await repository.Contacts.UpdateLastContactedOn(
                    contactDto.Id,
                    DateTime.UtcNow,
                    cancellationToken
                );

                return new Contact
                {
                    Id = contactDto.Id,
                    Name = contactDto.Name,
                    Email = contactDto.Email,
                    Phone = contactDto.Phone,
                    CompanyId = contactDto.CompanyId,
                };
            }

            await EnsureNoSoftDeletedContactOrCompany(createLeadCommand, cancellationToken);

            var company = await HandlerHelpers.GetOrCreateCompany(
                repository,
                createLeadCommand.CompanyName,
                createLeadCommand.CompanyIndustry,
                createLeadCommand.CompanyCustomIndustryName,
                cancellationToken
            );

            var newContact = new Contact
            {
                CompanyId = company.Id,
                Name = createLeadCommand.Name,
                Email = createLeadCommand.Email,
                Phone = normalizedPhone,
                CreatedBy = currentUser.EmployeeId,
                LastContactedOn = DateTime.UtcNow,
            };

            newContact.Id = await repository.Contacts.Create(newContact, cancellationToken);
            logger.LogInformation(
                "Created new contact {ContactId} for email {ContactEmail}",
                newContact.Id,
                newContact.Email
            );

            return newContact;
        }

        private async Task EnsureNoSoftDeletedContactOrCompany(
            CreateLeadCommand createLeadCommand,
            CancellationToken cancellationToken
        )
        {
            var contactMarkedForDeletion = await repository.Contacts.ExistsSoftDeletedByEmail(
                createLeadCommand.Email,
                cancellationToken
            );
            if (contactMarkedForDeletion)
            {
                throw new SoftDeletedLeadTargetException();
            }

            var normalizedCustomIndustryName = CompanyIndustryHelpers.NormalizeCustomIndustryName(
                createLeadCommand.CompanyIndustry,
                createLeadCommand.CompanyCustomIndustryName
            );
            var companyMarkedForDeletion =
                await repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                    createLeadCommand.CompanyName,
                    createLeadCommand.CompanyIndustry,
                    normalizedCustomIndustryName,
                    cancellationToken
                );
            if (companyMarkedForDeletion)
            {
                throw new SoftDeletedLeadTargetException();
            }
        }

        private static Lead CreateLead(long contactId, long salesRepId, LeadStatus status)
        {
            return new Lead
            {
                ContactId = contactId,
                SalesRepId = salesRepId,
                CreatedAt = DateTime.UtcNow,
                Status = status,
            };
        }

        private static FollowUp CreateInitialFollowUp(
            CreateLeadCommand command,
            long leadId,
            long assignedTo
        )
        {
            return new FollowUp
            {
                LeadId = leadId,
                AssignedTo = assignedTo,
                DueAt = command.InitialFollowUpDueAt,
                Notes = command.InitialFollowUpNotes,
                CompletedAt = null,
                CreatedAt = DateTime.UtcNow,
            };
        }

        private async Task EnqueueLeadEmailIfEnabled(
            long leadId,
            Contact contact,
            Employee salesRep,
            DateTime callbackTime,
            CancellationToken cancellationToken
        )
        {
            if (!EnvironmentSettings.GetBool("SALESPLATFORM_LEAD_EMAILS_ENABLED"))
            {
                return;
            }

            var productName = "product";
            string? productPitch = null;

            if (salesRep.CurrentProductId.HasValue)
            {
                var product = await repository.Products.GetById(
                    salesRep.CurrentProductId.Value,
                    cancellationToken
                );

                if (product != null)
                {
                    productName = product.Name;
                    productPitch = product.Description;
                }
            }

            scheduler.Enqueue<SendLeadInterestEmailJob>(job =>
                job.ExecuteAsync(
                    leadId,
                    contact.Email,
                    contact.Name,
                    productName,
                    productPitch,
                    callbackTime,
                    salesRep.Name
                )
            );
        }
    }
}
