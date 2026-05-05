using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Companies.Commands
{
    public record UpdateCompanyCommand(
        long Id,
        string Name,
        CompanyIndustry Industry,
        string? CustomIndustryName = null
    ) : ICommand;
}
