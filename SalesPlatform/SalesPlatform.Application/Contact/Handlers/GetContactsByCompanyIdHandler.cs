using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactsByCompanyIdHandler(
        ICurrentUser currentUser,
        IContactRepository contactRepo,
        ICompanyRepository companyRepo
    )
        : IQueryHandler<GetContactsByCompanyIdQuery, IReadOnlyList<Entities.Contact>>
    {
        public async Task<IReadOnlyList<Entities.Contact>> Handle(GetContactsByCompanyIdQuery query)
        {
            var company = await companyRepo.GetById(query.CompanyId);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }
            
            ContactGuards.EnsureCanReadDirectly(currentUser);
            
            return await contactRepo.GetByCompanyId(query.CompanyId);
        }
    }
}
