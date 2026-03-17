using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Common
{
    public static class HandlerHelpers
    {
        public static async Task<Company> GetOrCreateCompany(
            ICompanyRepository companyRepo,
            string name,
            CompanyIndustry industry
        )
        {
            var company = await companyRepo.GetByNameAndIndustry(name, industry);
            if (company != null)
            {
                return company;
            }

            var newCompany = new Company
            {
                Name = name,
                Industry = industry,
                CreatedAt = DateTime.UtcNow,
            };

            newCompany.Id = await companyRepo.Create(newCompany);

            return newCompany;
        }
    }
}
