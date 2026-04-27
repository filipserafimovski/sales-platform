using Hangfire.Client;
using Hangfire.Common;
using Hangfire.Server;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.Jobs;

public sealed class TenantJobFilter(
    ITenantContextAccessor tenantContextAccessor,
    ReviewerSessionService reviewerSessionService
) : JobFilterAttribute, IClientFilter, IServerFilter
{
    private const string SessionIdParameterName = "tenant-session-id";

    public void OnCreated(CreatedContext filterContext) { }

    public void OnCreating(CreatingContext filterContext)
    {
        var sessionId = tenantContextAccessor.Current?.SessionId;
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        filterContext.SetJobParameter(SessionIdParameterName, sessionId);
    }

    public void OnPerformed(PerformedContext filterContext)
    {
        reviewerSessionService.ClearTenantContext();
    }

    public void OnPerforming(PerformingContext filterContext)
    {
        var sessionId = filterContext.GetJobParameter<string?>(SessionIdParameterName);
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            reviewerSessionService.ClearTenantContext();
            return;
        }

        var tenantContext = reviewerSessionService
            .ResolveTenantContext(sessionId, CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        if (tenantContext is null)
        {
            throw new InvalidOperationException(
                $"Could not resolve tenant context for Hangfire job session '{sessionId}'."
            );
        }

        reviewerSessionService.SetTenantContext(tenantContext);
    }
}
