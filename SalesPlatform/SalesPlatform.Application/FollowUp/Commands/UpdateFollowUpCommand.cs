namespace SalesPlatform.Application.FollowUp.Commands
{
    public record UpdateFollowUpCommand(
        long Id,
        DateTime DueAt,
        string? Notes = null
    );
}
