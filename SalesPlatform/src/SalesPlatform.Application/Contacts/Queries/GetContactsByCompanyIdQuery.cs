using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Contacts.DTOs;

namespace SalesPlatform.Application.Contacts.Queries
{
    public record GetContactsByCompanyIdQuery(
        long CompanyId,
        int Page,
        int PageSize,
        string? Search = null,
        string? SortBy = null,
        SortDirection SortDirection = SortDirection.Desc
    ) : IQuery<PagedResult<ContactDto>>;
}
