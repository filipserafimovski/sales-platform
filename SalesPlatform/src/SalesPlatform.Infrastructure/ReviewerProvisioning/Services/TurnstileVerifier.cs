using System.Net.Http.Json;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class TurnstileVerifier(HttpClient httpClient, ReviewerEnvironmentOptions options)
    : ITurnstileVerifier
{
    private const string VerifyPath = "https://challenges.cloudflare.com/turnstile/v0/siteverify";

    public async Task Verify(string token, string? remoteIp, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.TurnstileSecretKey))
        {
            throw new InvalidOperationException(
                "SALESPLATFORM_TURNSTILE_SECRET_KEY is not configured."
            );
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException("Turnstile verification failed.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, VerifyPath);
        request.Content = new FormUrlEncodedContent(
            new Dictionary<string, string?>
            {
                ["secret"] = options.TurnstileSecretKey,
                ["response"] = token,
                ["remoteip"] = remoteIp,
            }
        );

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<TurnstileVerifyResponse>(
            cancellationToken
        );

        if (result?.Success != true)
        {
            throw new UnauthorizedAccessException("Turnstile verification failed.");
        }
    }

    private sealed record TurnstileVerifyResponse(bool Success);
}
