using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record MarkFollowUpCompletedRequest(
    DateTime CompletedAt,
    FollowUpCompletionResult Result,
    DateTime? NewFollowUpDueAt = null, 
    string? NewFollowUpNotes = null
);