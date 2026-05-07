namespace SalesPlatform.API.Requests;

public record CreateFollowUpRequest(long LeadId, long AssignedTo, DateTime DueAt, string? Notes);
