using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.NoCallList.Commands
{
    public record RemoveNoCallListEntryCommand(long EntryId) : ICommand;
}
