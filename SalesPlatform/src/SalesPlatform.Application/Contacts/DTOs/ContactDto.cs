namespace SalesPlatform.Application.Contacts.DTOs;

public sealed record ContactDto(
    long Id,
    string Name,
    string Email,
    string? Phone,
    long CompanyId,
    string CompanyName,
    DateTime? LastContactedOn
);
