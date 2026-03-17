using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contacts.Queries
{
    public record GetContactsByCompanyIdQuery(long CompanyId)
        : IQuery<IReadOnlyList<Domain.Entities.Contact>>;
}
