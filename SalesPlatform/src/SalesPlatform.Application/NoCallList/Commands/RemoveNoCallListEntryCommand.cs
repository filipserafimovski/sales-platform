using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.NoCallList.Commands
{
    public record RemoveNoCallListEntryCommand(long EntryId) : ICommand;
}
