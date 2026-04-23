using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Common
{
    public static class HandlerHelpers
    {
        public static async Task<Company> GetOrCreateCompany(
            IRepository repository,
            string name,
            CompanyIndustry industry,
            CancellationToken cancellationToken
        )
        {
            var company = await repository.Companies.GetByNameAndIndustry(
                name,
                industry,
                cancellationToken
            );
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

            newCompany.Id = await repository.Companies.Create(newCompany, cancellationToken);

            return newCompany;
        }

        public static async Task InvalidateCachedRevenueCollections(
            IRepository repository,
            ICache cache,
            Order order,
            CancellationToken cancellationToken
        )
        {
            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueByCompanyPrefix(),
                cancellationToken
            );

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueByIndustryPrefix(),
                cancellationToken
            );

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesRepPrefix(),
                cancellationToken
            );

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesManagerPrefix(null),
                cancellationToken
            );

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesRepPrefix(order.SalesRepId),
                cancellationToken
            );

            var salesRep =
                await repository.Employees.GetById(order.SalesRepId, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {order.SalesRepId} not found");

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesManagerPrefix(salesRep.ManagerId),
                cancellationToken
            );
        }

        public static async Task InvalidateCachedProductsCollection(
            ICache cache,
            CancellationToken cancellationToken
        )
        {
            await cache.RemoveByPrefixAsync(CacheKeys.Products.GetAll(), cancellationToken);
        }

        public static async Task InvalidateCachedEmployeeCollections(
            ICache cache,
            CancellationToken cancellationToken,
            IEnumerable<long>? managerIds = null,
            bool invalidateAllEmployeesCollection = false
        )
        {
            if (invalidateAllEmployeesCollection)
            {
                await cache.RemoveByPrefixAsync(CacheKeys.Employees.GetAll(), cancellationToken);
            }

            if (managerIds is not null)
            {
                foreach (var managerId in managerIds.Distinct())
                {
                    await cache.RemoveByPrefixAsync(
                        CacheKeys.Employees.GetAllManagedBy(managerId),
                        cancellationToken
                    );
                }
            }
        }
    }
}
