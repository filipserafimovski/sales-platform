using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.NoCallList.Queries;

public record CheckContactNoCallQuery(long ContactId) : IQuery<bool>;
