using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record DeleteFollowUpCommand(long Id) : ICommand;
}
