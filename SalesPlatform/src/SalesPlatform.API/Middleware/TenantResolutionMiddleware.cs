using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.API.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext httpContext,
        ReviewerSessionService reviewerSessionService
    )
    {
        try
        {
            if (
                !httpContext.Request.Headers.TryGetValue(
                    TenantConstants.SessionHeaderName,
                    out var sessionIdValues
                )
            )
            {
                reviewerSessionService.ClearTenantContext();
                await next(httpContext);
                return;
            }

            var sessionId = sessionIdValues.ToString().Trim();
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                reviewerSessionService.ClearTenantContext();
                await next(httpContext);
                return;
            }

            var tenantContext = await reviewerSessionService.ResolveTenantContext(
                sessionId,
                httpContext.RequestAborted
            );

            if (tenantContext is null)
            {
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                await httpContext.Response.WriteAsJsonAsync(
                    new { error = "Tenant session was not found or is no longer active." },
                    httpContext.RequestAborted
                );
                return;
            }

            reviewerSessionService.SetTenantContext(tenantContext);
            await next(httpContext);
        }
        finally
        {
            reviewerSessionService.ClearTenantContext();
        }
    }
}
