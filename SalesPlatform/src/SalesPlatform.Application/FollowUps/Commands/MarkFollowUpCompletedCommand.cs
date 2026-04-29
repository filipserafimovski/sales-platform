using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Commands
{
    public record MarkFollowUpCompletedCommand(
        long Id,
        DateTime CompletedAt,
        FollowUpCompletionResult Result,
        DateTime? NewFollowUpDueAt = null, // optional fields: only needed when
        string? NewFollowUpNotes = null // result == NotReady
    ) : ICommand<FollowUpCompletionDto>;
}
