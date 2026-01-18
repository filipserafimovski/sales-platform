namespace SalesPlatform.Domain.Commission
{
    internal static class CommissionConstants
    {
        public static readonly decimal BaseSalesRepMultiplier = 0.05m;
        public static readonly decimal Tier1SalesRepMultiplier = 0.075m;
        public static readonly decimal Tier2SalesRepMultiplier = 0.10m;

        public static readonly decimal BaseSalesManagerMultiplier = 0.03m;
        public static readonly decimal Tier1SalesManagerMultiplier = 0.05m;
        public static readonly decimal Tier2SalesManagerMultiplier = 0.07m;

        public static readonly decimal Tier1SalesRepThreshold = 10_000m;
        public static readonly decimal Tier2SalesRepThreshold = 20_000m;

        public static readonly decimal Tier1SalesManagerThreshold = 50_000m;
        public static readonly decimal Tier2SalesManagerThreshold = 100_000m;
    }
}
