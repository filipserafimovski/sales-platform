namespace SalesPlatform.Application.FollowUps.DTOs;

public class FollowUpDto
{
    public long Id { get; init; }
    public long LeadId { get; init; }
    public long AssignedTo { get; init; }
    public string ContactName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Phone { get; init; }
    public string CompanyName { get; init; } = "";
    public long LeadOwnerId { get; init; }
    public string LeadOwnerName { get; init; } = "";
    public DateTime DueAt { get; init; }
    public bool IsOverdue { get; set; }
    public string? Notes { get; init; }
    public DateTime? CompletedAt { get; init; }
    public DateTime CreatedAt { get; init; }
}
