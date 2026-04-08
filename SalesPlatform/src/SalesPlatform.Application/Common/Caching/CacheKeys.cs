namespace SalesPlatform.Application.Common.Caching;

public static class CacheKeys
{
    public static class Analytics
    {
        private const string Base = "analytics:revenue:";

        public static string RevenueByCompany() => Base + "ByCompany";

        public static string RevenueByIndustry() => Base + "ByIndustry";

        public static string RevenueBySalesManagerPrefix(long? managerId) =>
            $"{Base}salesManager:{managerId ?? 0}";

        public static string RevenueBySalesRepPrefix(long? repId) => $"{Base}salesRep:{repId ?? 0}";

        public static string RevenueBySalesManager(
            long? managerId,
            DateTime? startDate = null,
            DateTime? endDate = null
        )
        {
            var key = RevenueBySalesManagerPrefix(managerId);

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

        public static string RevenueBySalesRep(
            long? repId,
            DateTime? startDate = null,
            DateTime? endDate = null
        )
        {
            var key = RevenueBySalesRepPrefix(repId);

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
