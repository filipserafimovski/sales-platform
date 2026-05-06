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
            string? customIndustryName,
            CancellationToken cancellationToken
        )
        {
            var normalizedCustomIndustryName = CompanyIndustryHelpers.NormalizeCustomIndustryName(
                industry,
                customIndustryName
            );
            var company = await repository.Companies.GetByNameAndIndustry(
                name,
                industry,
                normalizedCustomIndustryName,
                cancellationToken
            );
            if (company != null)
            {
                return new Company()
                {
                    Id = company.Id,
                    CreatedAt = company.CreatedAt,
                    CustomIndustryName = company.CustomIndustryName,
                    Industry = company.Industry,
                    Name = company.Name,
                };
            }

            var softDeletedExists = await repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                name,
                industry,
                normalizedCustomIndustryName,
                cancellationToken
            );
            if (softDeletedExists)
            {
                throw new SoftDeletedCompanyExistsException();
            }

            var newCompany = new Company
            {
                Name = name,
                CustomIndustryName = normalizedCustomIndustryName,
                Industry = industry,
                CreatedAt = DateTime.UtcNow,
            };

            newCompany.Id = await repository.Companies.Create(newCompany, cancellationToken);

            return newCompany;
        }

        public static async Task<LeadCascadeDeleteResult> SoftDeleteLeadGraph(
            IRepository repository,
            long leadId,
            CancellationToken cancellationToken
        )
        {
            var deletedFollowUps = await repository.FollowUps.SoftDeleteByLeadId(
                leadId,
                cancellationToken
            );
            var deletedOrders = await repository.Orders.SoftDeleteByLeadId(
                leadId,
                cancellationToken
            );

            return new LeadCascadeDeleteResult(deletedFollowUps, deletedOrders);
        }

        public static async Task<ContactCascadeDeleteResult> SoftDeleteContactGraph(
            IRepository repository,
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var leadIds = await repository.Leads.GetIdsByContactId(contactId, cancellationToken);

            var contactRows = await repository.Contacts.SoftDelete(contactId, cancellationToken);
            if (contactRows <= 0)
            {
                throw new NotFoundException($"Contact with Id = {contactId} not found");
            }

            var deletedNoCallListEntries = await repository.NoCallList.HardDeleteByContactId(
                contactId,
                cancellationToken
            );

            var deletedFollowUps = 0;
            var deletedOrders = 0;
            foreach (var leadId in leadIds)
            {
                var leadRows = await repository.Leads.SoftDelete(leadId, cancellationToken);
                if (leadRows <= 0)
                {
                    throw new NotFoundException($"Lead with Id = {leadId} not found");
                }

                var deleteResult = await SoftDeleteLeadGraph(repository, leadId, cancellationToken);
                deletedFollowUps += deleteResult.FollowUps;
                deletedOrders += deleteResult.Orders;
            }

            return new ContactCascadeDeleteResult(
                leadIds.Count,
                deletedFollowUps,
                deletedOrders,
                deletedNoCallListEntries
            );
        }

        public static async Task InvalidateCachedRevenueCollections(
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

            await cache.RemoveByPrefixAsync(
                CacheKeys.Analytics.RevenueBySalesManagerPrefix(order.OverseenByManagerId),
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

    public readonly record struct LeadCascadeDeleteResult(int FollowUps, int Orders);

    public readonly record struct ContactCascadeDeleteResult(
        int Leads,
        int FollowUps,
        int Orders,
        int NoCallListEntries
    );
}
