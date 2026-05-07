using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.NoCallList.Commands
{
    public record HardDeleteNoCallListEntryCommand(long EntryId) : ICommand;
}
