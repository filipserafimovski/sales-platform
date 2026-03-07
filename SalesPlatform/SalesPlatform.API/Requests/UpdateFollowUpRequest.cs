namespace SalesPlatform.API.Requests;

public record UpdateFollowUpRequest(
    DateTime DueAt,
    string? Notes = null
);