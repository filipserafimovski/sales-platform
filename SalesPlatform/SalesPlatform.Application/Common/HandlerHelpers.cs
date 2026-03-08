using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Common
{
    public static class HandlerHelpers
    {
        public static async Task<Entities.Company> GetOrCreateCompany(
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

            var newCompany = new Entities.Company
            {
                Name = name,
                Industry = industry,
                CreatedAt = DateTime.UtcNow
            };
            
            newCompany.Id = await companyRepo.Create(newCompany);
            
            return newCompany;
        }
    }
}
