using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckCompanyNoCallHandler(INoCallListRepository repo)
    : IQueryHandler<CheckCompanyNoCallQuery, bool>
{
    public async Task<bool> Handle(CheckCompanyNoCallQuery query)
    {
        return await repo.IsCompanyBlocked(query.CompanyId);
    }
}
