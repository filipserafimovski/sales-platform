using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Company.Commands
{
    public record CreateCompanyCommand(string Name, CompanyIndustry Industry);
}
