using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Contacts.DTOs;

namespace SalesPlatform.Application.Contacts.Queries
{
    public record GetContactByIdQuery(long Id) : IQuery<ContactDto>;
}
