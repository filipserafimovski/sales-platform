using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsByContactIdHandler(
        ICurrentUser currentUser,
        ILeadRepository leadRepo,
        IContactRepository contactRepo
    )
        : IQueryHandler<GetLeadsByContactIdQuery, IReadOnlyList<Entities.Lead>>
    {
        public async Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsByContactIdQuery query)
        {
            LeadGuards.EnsureCanViewByContact(currentUser);

            var contact = await contactRepo.GetById(query.ContactId);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.ContactId} not found");
            }
            
            return await leadRepo.GetByContactId(query.ContactId);
        }
    }
}
