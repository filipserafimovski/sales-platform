using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Common
{
    public static class HandlerHelpers
    {
        public static async Task<long> GetOrCreateCompany(
            ICompanyRepository companyRepo,
            string name,
            CompanyIndustry industry
        )
        {
            var company = await companyRepo.GetByNameAndIndustry(name, industry);
            if (company != null)
            {
                return company.Id;
            }

            return await companyRepo.Create(
                new Entities.Company
                {
                    Name = name,
                    Industry = industry,
                    CreatedAt = DateTime.UtcNow
                }
            );
        }
    }
}
