using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckContactNoCallHandler(INoCallListRepository repo)
    : IQueryHandler<CheckContactNoCallQuery, bool>
{
    public async Task<bool> Handle(CheckContactNoCallQuery query)
    {
        return await repo.IsContactBlocked(query.ContactId);
    }
}
