namespace SalesPlatform.Domain.Entities;

public record CommissionPreview(
    decimal TotalRevenue,
    decimal Commission,
    decimal CommissionRatePercent
);
