using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.NoCallList.Commands
{
    public record AddNoCallListEntryCommand(long? ContactId, long? CompanyId, string Reason)
        : ICommand<long>;
}
