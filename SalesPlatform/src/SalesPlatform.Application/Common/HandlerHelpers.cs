using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Common
{
    public static class HandlerHelpers
    {
        public static async Task<Company> GetOrCreateCompany(
            ICompanyRepository companyRepo,
            string name,
            CompanyIndustry industry,
            CancellationToken cancellationToken
        )
        {
            var company = await companyRepo.GetByNameAndIndustry(name, industry, cancellationToken);
            if (company != null)
            {
                return new Company()
                {
                    Id = company.Id,
                    CreatedAt = company.CreatedAt,
                    Industry = company.Industry,
                    Name = company.Name,
                };
            }

            var newCompany = new Company
            {
                Name = name,
                Industry = industry,
                CreatedAt = DateTime.UtcNow,
            };

            newCompany.Id = await companyRepo.Create(newCompany, cancellationToken);

            return newCompany;
        }
    }
}
