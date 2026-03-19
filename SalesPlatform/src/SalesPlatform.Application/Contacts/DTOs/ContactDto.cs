namespace SalesPlatform.Application.Contacts.DTOs;

public sealed record ContactDto(
    long Id,
    string Name,
    string Email,
    string? Phone,
    string CompanyName,
    DateTime? LastContactedOn
);
