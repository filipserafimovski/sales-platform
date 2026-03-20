using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Contacts.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class GetContactsByCompanyIdHandler(
        ILogger<GetContactsByCompanyIdHandler> logger,
        ICurrentUser currentUser,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    ) : IQueryHandler<GetContactsByCompanyIdQuery, IReadOnlyList<ContactDto>>
    {
        public async Task<IReadOnlyList<ContactDto>> Handle(
            GetContactsByCompanyIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var company = await companyRepo.GetById(query.CompanyId, cancellationToken);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }

            ContactGuards.EnsureCanReadDirectly(currentUser);

            logger.LogInformation(
                "Contacts in company {CompanyId} fetched by employee {EmployeeId}",
                query.CompanyId,
                currentUser.EmployeeId
            );

            return await contactRepo.GetByCompanyId(query.CompanyId, cancellationToken);
        }
    }
}
