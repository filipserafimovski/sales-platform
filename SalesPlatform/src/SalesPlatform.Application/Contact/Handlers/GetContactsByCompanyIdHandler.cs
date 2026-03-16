using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactsByCompanyIdHandler(
        ILogger<GetContactsByCompanyIdHandler> logger,
        ICurrentUser currentUser,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    ) : IQueryHandler<GetContactsByCompanyIdQuery, IReadOnlyList<Entities.Contact>>
    {
        public async Task<IReadOnlyList<Entities.Contact>> Handle(GetContactsByCompanyIdQuery query)
        {
            var company = await companyRepo.GetById(query.CompanyId);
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

            return await contactRepo.GetByCompanyId(query.CompanyId);
        }
    }
}
