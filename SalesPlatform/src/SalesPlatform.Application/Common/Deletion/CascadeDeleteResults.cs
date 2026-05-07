namespace SalesPlatform.Application.Common.Deletion
{
    public readonly record struct LeadCascadeSoftDeleteResult(int FollowUps, int Orders);

    public readonly record struct LeadCascadeHardDeleteResult(
        int Leads,
        int FollowUps,
        int Orders,
        int OrderItems
    );

    public readonly record struct ContactCascadeSoftDeleteResult(
        int Leads,
        int FollowUps,
        int Orders,
        int NoCallListEntries
    );

    public readonly record struct ContactCascadeHardDeleteResult(
        int Contacts,
        int Leads,
        int FollowUps,
        int Orders,
        int OrderItems,
        int NoCallListEntries
    );

    public readonly record struct CompanyCascadeHardDeleteResult(
        int Contacts,
        int Leads,
        int FollowUps,
        int Orders,
        int OrderItems,
        int NoCallListEntries
    );
}
