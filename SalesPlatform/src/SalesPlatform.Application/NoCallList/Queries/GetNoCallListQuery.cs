using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.NoCallList.DTOs;

namespace SalesPlatform.Application.NoCallList.Queries;

public record GetNoCallListQuery() : IQuery<IReadOnlyList<NoCallListEntryDto>>;
