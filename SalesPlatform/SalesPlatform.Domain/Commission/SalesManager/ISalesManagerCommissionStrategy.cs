namespace SalesPlatform.Domain.Commission.SalesManager
{
    public interface ISalesManagerCommissionStrategy
    {
        decimal Calculate(decimal cumulativeRevenue);
    }
}
