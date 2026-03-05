using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.NoCallList.Commands
{
    public record AddNoCallListEntryCommand(
        long? ContactId,
        long? CompanyId,
        string Reason
    ): ICommand<long>;
}
