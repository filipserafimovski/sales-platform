using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.NoCallList.Queries;

public record CheckContactNoCallQuery(long ContactId) : IQuery<bool>;
