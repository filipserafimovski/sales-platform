namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

public static class ReviewerProvisioningStage
{
    public const string Failed = "failed";
    public const string ProvisioningDatabase = "provisioning_database";
    public const string Queued = "queued";
    public const string Ready = "ready";
    public const string Seeding = "seeding";
}
