using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckContactNoCallHandler(
    INoCallListRepository repo
)
{
    public async Task<bool> Handle(
        CheckContactNoCallQuery query
    )
    {
        return await repo.IsContactBlocked(query.ContactId);
    }
}