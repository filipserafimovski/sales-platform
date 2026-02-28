using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckContactNoCallHandler(
    ICurrentUser currentUser,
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