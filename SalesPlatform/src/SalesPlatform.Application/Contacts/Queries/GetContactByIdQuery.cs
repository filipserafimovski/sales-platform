using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contacts.Queries
{
    public record GetContactByIdQuery(long Id) : IQuery<Domain.Entities.Contact>;
}
