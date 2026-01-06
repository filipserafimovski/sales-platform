namespace SalesPlatform.Application.FollowUp.Commands
{
    public record MarkFollowUpCompletedCommand(
        long Id,
        DateTime CompletedAt
    );
}
