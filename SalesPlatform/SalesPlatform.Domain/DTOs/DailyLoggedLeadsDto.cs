namespace SalesPlatform.Application.Analytics.DTOs;

public record DailyLoggedLeadsDto(
    DateTime Date,
    int Count
);