using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers;

public class RemoveExpiringNclHandler(INoCallListRepository repo)
    : ICommandHandler<RemoveExpiringNclCommand>
{
    public Task Handle(RemoveExpiringNclCommand command)
    {
        return repo.RemoveExpiringToday();
    }
}
