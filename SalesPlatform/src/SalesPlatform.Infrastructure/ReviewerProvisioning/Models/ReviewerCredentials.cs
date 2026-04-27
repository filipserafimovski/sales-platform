namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

public sealed record ReviewerCredentials(
    string AdminEmail,
    string AdminPassword,
    string ManagerEmail,
    string ManagerPassword,
    string SalesRepEmail,
    string SalesRepPassword
);
