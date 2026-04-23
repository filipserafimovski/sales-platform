namespace SalesPlatform.Application.Common.Caching;

public static class CacheKeys
{
    public static class Analytics
    {
        private const string Base = "analytics:revenue:";
        private const string CompanyPrefix = Base + "ByCompany";
        private const string IndustryPrefix = Base + "ByIndustry";

        public static string RevenueByCompanyPrefix() => CompanyPrefix;

        public static string RevenueByIndustryPrefix() => IndustryPrefix;

        public static string RevenueByCompany(
            DateTime? startDate = null,
            DateTime? endDate = null
        ) => BuildDateScopedKey(CompanyPrefix, startDate, endDate);

        public static string RevenueByIndustry(
            DateTime? startDate = null,
            DateTime? endDate = null
        ) => BuildDateScopedKey(IndustryPrefix, startDate, endDate);

        public static string RevenueBySalesManagerPrefix(long? managerId) =>
            $"{Base}salesManager:{managerId ?? 0}";

        public static string RevenueBySalesRepPrefix() => $"{Base}salesRep:";

        public static string RevenueBySalesRepPrefix(long? repId, long? managerId = null) =>
            $"{Base}salesRep:{repId ?? 0}:manager:{managerId ?? 0}";

        public static string RevenueBySalesManager(
            long? managerId,
            DateTime? startDate = null,
            DateTime? endDate = null
        ) => BuildDateScopedKey(RevenueBySalesManagerPrefix(managerId), startDate, endDate);

        public static string RevenueBySalesRep(
            long? repId,
            long? managerId = null,
            DateTime? startDate = null,
            DateTime? endDate = null
        ) => BuildDateScopedKey(RevenueBySalesRepPrefix(repId, managerId), startDate, endDate);

        private static string BuildDateScopedKey(
            string prefix,
            DateTime? startDate,
            DateTime? endDate
        )
        {
            var key = prefix;

            if (startDate.HasValue)
            {
                key += $":startDate={startDate.Value:yyyyMMdd}";
            }

            if (endDate.HasValue)
            {
                key += $":endDate={endDate.Value:yyyyMMdd}";
            }

            return key;
        }
    }

    public static class Products
    {
        public static string GetAll() => "products:all";
    }

    public static class Employees
    {
        public static string GetAll() => "employees:all";

        public static string GetAllManagedBy(long managerId) => $"employees:managedBy:{managerId}";
    }

    public const string NoCallList = "no-call-list";
}
