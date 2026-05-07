using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record CreateContactCommand(
        string CompanyName,
        CompanyIndustry CompanyIndustry,
        string Name,
        string Email,
        string? Phone,
        string? CompanyCustomIndustryName = null
    ) : ICommand<long>;
}
