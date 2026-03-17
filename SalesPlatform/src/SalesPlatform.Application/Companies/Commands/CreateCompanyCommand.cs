using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Companies.Commands
{
    public record CreateCompanyCommand(string Name, CompanyIndustry Industry) : ICommand<long>;
}
