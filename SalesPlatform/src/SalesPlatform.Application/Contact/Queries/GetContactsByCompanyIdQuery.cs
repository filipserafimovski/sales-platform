using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contact.Queries
{
    public record GetContactsByCompanyIdQuery(long CompanyId)
        : IQuery<IReadOnlyList<Domain.Entities.Contact>>;
}
