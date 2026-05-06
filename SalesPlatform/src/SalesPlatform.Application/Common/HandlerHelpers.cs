using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Deletion;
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

        public static async Task<LeadCascadeSoftDeleteResult> SoftDeleteLeadGraph(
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

            return new LeadCascadeSoftDeleteResult(deletedFollowUps, deletedOrders);
        }

        public static async Task<ContactCascadeSoftDeleteResult> SoftDeleteContactGraph(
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

            return new ContactCascadeSoftDeleteResult(
                leadIds.Count,
                deletedFollowUps,
                deletedOrders,
                deletedNoCallListEntries
            );
        }

        public static async Task HardDeleteOrderGraph(
            IRepository repository,
            long orderId,
            CancellationToken cancellationToken
        )
        {
            await repository.OrderItems.HardDeleteByOrderId(orderId, cancellationToken);

            var deletedOrders = await repository.Orders.HardDelete(orderId, cancellationToken);
            if (deletedOrders <= 0)
            {
                throw new NotFoundException($"Deleted order with Id = {orderId} not found");
            }
        }

        public static async Task<LeadCascadeHardDeleteResult> HardDeleteLeadGraph(
            IRepository repository,
            long leadId,
            CancellationToken cancellationToken
        )
        {
            var deletedOrderItems = await repository.OrderItems.HardDeleteByLeadId(
                leadId,
                cancellationToken
            );
            var deletedOrders = await repository.Orders.HardDeleteByLeadId(
                leadId,
                cancellationToken
            );
            var deletedFollowUps = await repository.FollowUps.HardDeleteByLeadId(
                leadId,
                cancellationToken
            );
            var deletedLeads = await repository.Leads.HardDelete(leadId, cancellationToken);
            if (deletedLeads <= 0)
            {
                throw new NotFoundException($"Deleted lead with Id = {leadId} not found");
            }

            return new LeadCascadeHardDeleteResult(
                deletedLeads,
                deletedFollowUps,
                deletedOrders,
                deletedOrderItems
            );
        }

        public static async Task<ContactCascadeHardDeleteResult> HardDeleteContactGraph(
            IRepository repository,
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var leadIds = await repository.Leads.GetIdsByContactId(
                contactId,
                cancellationToken,
                includeSoftDeleted: true
            );

            var deletedNoCallListEntries = await repository.NoCallList.HardDeleteByContactId(
                contactId,
                cancellationToken
            );

            var deletedLeads = 0;
            var deletedFollowUps = 0;
            var deletedOrders = 0;
            var deletedOrderItems = 0;
            foreach (var leadId in leadIds)
            {
                var deleteResult = await HardDeleteLeadGraph(repository, leadId, cancellationToken);
                deletedLeads += deleteResult.Leads;
                deletedFollowUps += deleteResult.FollowUps;
                deletedOrders += deleteResult.Orders;
                deletedOrderItems += deleteResult.OrderItems;
            }

            var deletedContacts = await repository.Contacts.HardDelete(
                contactId,
                cancellationToken
            );
            if (deletedContacts <= 0)
            {
                throw new NotFoundException($"Deleted contact with Id = {contactId} not found");
            }

            return new ContactCascadeHardDeleteResult(
                deletedContacts,
                deletedLeads,
                deletedFollowUps,
                deletedOrders,
                deletedOrderItems,
                deletedNoCallListEntries
            );
        }

        public static async Task<CompanyCascadeHardDeleteResult> HardDeleteCompanyGraph(
            IRepository repository,
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var contactIds = await repository.Contacts.GetIdsByCompanyId(
                companyId,
                cancellationToken,
                includeSoftDeleted: true
            );

            var deletedNoCallListEntries = await repository.NoCallList.HardDeleteByCompanyId(
                companyId,
                cancellationToken
            );

            var deletedContacts = 0;
            var deletedLeads = 0;
            var deletedFollowUps = 0;
            var deletedOrders = 0;
            var deletedOrderItems = 0;
            foreach (var contactId in contactIds)
            {
                var deleteResult = await HardDeleteContactGraph(
                    repository,
                    contactId,
                    cancellationToken
                );
                deletedContacts += deleteResult.Contacts;
                deletedLeads += deleteResult.Leads;
                deletedFollowUps += deleteResult.FollowUps;
                deletedOrders += deleteResult.Orders;
                deletedOrderItems += deleteResult.OrderItems;
                deletedNoCallListEntries += deleteResult.NoCallListEntries;
            }

            var deletedCompanies = await repository.Companies.HardDelete(
                companyId,
                cancellationToken
            );
            if (deletedCompanies <= 0)
            {
                throw new NotFoundException($"Deleted company with Id = {companyId} not found");
            }

            return new CompanyCascadeHardDeleteResult(
                deletedContacts,
                deletedLeads,
                deletedFollowUps,
                deletedOrders,
                deletedOrderItems,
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

        public static async Task InvalidateRevenueAnalytics(
            ICache cache,
            IRepository repository,
            Order order,
            CancellationToken cancellationToken
        )
        {
            await InvalidateCachedRevenueCollections(cache, order, cancellationToken);

            var (quarterStart, quarterEnd) = DateTimeHelpers.GetCurrentQuarter();
            await repository.Analytics.RebuildQuarterlyLeaderboard(
                quarterStart,
                quarterEnd,
                cancellationToken
            );
        }

        public static async Task InvalidateAffectedCaches(
            ICache cache,
            IRepository repository,
            int noCallListEntries,
            CancellationToken cancellationToken
        )
        {
            if (noCallListEntries > 0)
            {
                await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
            }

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

            var (quarterStart, quarterEnd) = DateTimeHelpers.GetCurrentQuarter();
            await repository.Analytics.RebuildQuarterlyLeaderboard(
                quarterStart,
                quarterEnd,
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
