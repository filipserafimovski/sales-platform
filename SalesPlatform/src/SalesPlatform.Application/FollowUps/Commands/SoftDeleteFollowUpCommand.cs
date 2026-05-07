using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record SoftDeleteFollowUpCommand(long Id) : ICommand;
}
