namespace SalesPlatform.Domain.Commission.SalesRep
{
    public interface ISalesRepCommissionStrategy
    {
        decimal Calculate(decimal revenue);
    }
}
