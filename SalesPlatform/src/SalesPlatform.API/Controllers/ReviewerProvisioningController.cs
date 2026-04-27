using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SalesPlatform.API.Requests;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Jobs;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/reviewer-provisioning/sessions")]
public class ReviewerProvisioningController(
    IBackgroundJobScheduler scheduler,
    IJobMetrics metrics,
    ReviewerEnvironmentOptions options,
    ReviewerSessionService reviewerSessionService,
    ITurnstileVerifier turnstileVerifier
) : ControllerBase
{
    [HttpPost("")]
    [EnableRateLimiting("reviewer-provisioning")]
    public async Task<IActionResult> Start(
        [FromBody] StartReviewerProvisioningRequest request,
        CancellationToken cancellationToken
    )
    {
        if (!options.Enabled)
        {
            throw new InvalidOperationException("Reviewer provisioning is not configured.");
        }

        await turnstileVerifier.Verify(
            request.TurnstileToken,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken
        );

        var browserSessionId = GetOrCreateBrowserSessionId();
        var browserSessionIdHash = ReviewerEnvironmentOptions.BuildBrowserSessionIdHash(
            browserSessionId
        );

        var result = await reviewerSessionService.CreateOrReuse(
            browserSessionIdHash,
            cancellationToken
        );

        if (result.Created)
        {
            scheduler.Enqueue<ProvisionReviewerEnvironmentJob>(job =>
                job.ExecuteAsync(result.Session.SessionId)
            );

            metrics.JobEnqueued();
        }

        return Ok(ToResponse(result.Session));
    }

    [HttpGet("{sessionId}")]
    public async Task<IActionResult> Get(string sessionId, CancellationToken cancellationToken)
    {
        var session = await reviewerSessionService.GetBySessionId(sessionId, cancellationToken);
        if (session is null)
        {
            return NotFound(new { error = "Reviewer session was not found." });
        }

        return Ok(ToResponse(session));
    }

    private static object ToResponse(ReviewerSession session)
    {
        return new
        {
            session.SessionId,
            session.Status,
            session.Stage,
            session.CreatedAtUtc,
            session.ExpiresAtUtc,
            session.FailureReason,
            Credentials = string.Equals(
                session.Status,
                ReviewerSessionStatus.Ready,
                StringComparison.Ordinal
            )
                ? session.Credentials
                : null,
        };
    }

    private string GetOrCreateBrowserSessionId()
    {
        if (Request.Cookies.TryGetValue(options.BrowserSessionCookieName, out var existing))
        {
            return existing;
        }

        var browserSessionId = Convert
            .ToHexString(RandomNumberGenerator.GetBytes(32))
            .ToLowerInvariant();

        Response.Cookies.Append(
            options.BrowserSessionCookieName,
            browserSessionId,
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps,
                Expires = DateTimeOffset.UtcNow.Add(options.SessionTtl),
            }
        );

        return browserSessionId;
    }
}
