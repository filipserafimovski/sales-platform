namespace SalesPlatform.API.Requests;

public record UpdateContactRequest(
    string Name,
    string Email,
    string? Phone,
    DateTime? LastContactedOn
);
