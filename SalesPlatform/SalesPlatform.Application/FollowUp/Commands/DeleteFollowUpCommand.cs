using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUp.Commands
{
    public record DeleteFollowUpCommand(long Id) : ICommand;
}
