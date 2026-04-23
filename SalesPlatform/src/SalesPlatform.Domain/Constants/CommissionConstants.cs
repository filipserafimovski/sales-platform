namespace SalesPlatform.Domain.Constants
{
    public static class CommissionConstants
    {
        public const decimal BaseSalesRepMultiplier = 0.05m;
        public const decimal Tier1SalesRepMultiplier = 0.075m;
        public const decimal Tier2SalesRepMultiplier = 0.10m;

        public const decimal BaseSalesManagerMultiplier = 0.03m;
        public const decimal Tier1SalesManagerMultiplier = 0.05m;
        public const decimal Tier2SalesManagerMultiplier = 0.07m;

        public const decimal Tier1SalesRepThreshold = 10_000m;
        public const decimal Tier2SalesRepThreshold = 20_000m;

        public const decimal Tier1SalesManagerThreshold = 50_000m;
        public const decimal Tier2SalesManagerThreshold = 100_000m;

        public static decimal MultiplierToPercent(decimal multiplier) => multiplier * 100m;
    }
}
