using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contact.Queries
{
    public record GetContactByIdQuery(long Id) : IQuery<Domain.Entities.Contact?>;
}
