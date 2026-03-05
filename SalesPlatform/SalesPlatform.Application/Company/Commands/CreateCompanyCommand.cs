using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Company.Commands
{
    public record CreateCompanyCommand(string Name, CompanyIndustry Industry)
        : ICommand<long>;
}
