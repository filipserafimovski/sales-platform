namespace SalesPlatform.Application.Analytics.DTOs;

public record MonthlyLoggedLeadsDto(
    int Year,
    int Month,
    int Count
);