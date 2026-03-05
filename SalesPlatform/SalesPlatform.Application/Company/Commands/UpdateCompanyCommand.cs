using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Company.Commands
{
    public record UpdateCompanyCommand(long Id, string Name, CompanyIndustry Industry) : ICommand;
}
