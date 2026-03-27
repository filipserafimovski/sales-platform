using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.NoCallList.Queries;

public record CheckCompanyNoCallQuery(long CompanyId) : IQuery<bool>;
