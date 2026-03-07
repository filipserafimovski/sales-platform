using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUp.Commands
{
    public record MarkFollowUpCompletedCommand(
        long Id,
        DateTime CompletedAt,
        FollowUpCompletionResult Result,
        DateTime? NewFollowUpDueAt = null,  // optional fields: only needed when
        string? NewFollowUpNotes = null     // result == NotReady
    ) : ICommand;
}
