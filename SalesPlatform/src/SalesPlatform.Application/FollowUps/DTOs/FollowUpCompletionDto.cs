using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.DTOs;

public sealed record FollowUpCompletionDto(
    long FollowUpId,
    long LeadId,
    FollowUpCompletionResult Result,
    LeadStatus LeadStatus,
    long? OrderId
);
