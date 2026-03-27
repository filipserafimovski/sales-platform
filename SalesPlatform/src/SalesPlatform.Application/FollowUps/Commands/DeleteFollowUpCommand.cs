using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record DeleteFollowUpCommand(long Id) : ICommand;
}
