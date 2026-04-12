namespace SalesPlatform.Application.NoCallList.DTOs;

public class NoCallListEntryDto
{
    public long Id { get; init; }
    public long? ContactId { get; init; }
    public string? ContactName { get; init; }
    public string? ContactEmail { get; init; }
    public long? CompanyId { get; init; }
    public string? CompanyName { get; init; }
    public string Reason { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public long CreatedBy { get; init; }
    public string CreatedByEmail { get; init; } = "";
    public DateTime? ExpiresAt { get; init; }
}
