using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.NoCallList.Queries;

public record CheckCompanyNoCallQuery(long CompanyId) : IQuery<bool>;
