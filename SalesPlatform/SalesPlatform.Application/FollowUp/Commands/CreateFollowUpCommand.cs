namespace SalesPlatform.Application.FollowUp.Commands
{
    public record CreateFollowUpCommand(
        long LeadId,
        long AssignedTo,
        DateTime DueAt,
        string? Notes
    );
}
