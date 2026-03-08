namespace SalesPlatform.Domain.Entities;

public class FollowUpComposite
{
    public long FollowUpId { get; init; }
    
    public long LeadId { get; init; }
    
    public long ContactId { get; init; }
    
    public string ContactName { get; init; } = "";
    
    public string Email { get; init; } = "";
    
    public string? Phone { get; init; }
    
    public string CompanyName { get; init; } = "";
    
    public DateTime DueAt { get; init; }
    
    public bool IsOverdue => DueAt < DateTime.UtcNow;
    
    public string? Notes { get; init; }
}