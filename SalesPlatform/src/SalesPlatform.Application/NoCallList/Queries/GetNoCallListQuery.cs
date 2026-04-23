using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.NoCallList.DTOs;

namespace SalesPlatform.Application.NoCallList.Queries;

public record GetNoCallListQuery(int Page, int PageSize, string? Search = null)
    : IQuery<PagedResult<NoCallListEntryDto>>;
