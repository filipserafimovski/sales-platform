using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Notifications;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public sealed class SendLeadInterestEmailJob(IEmailSender emailSender, IJobExecutor jobExecutor)
    : IBackgroundJob
{
    public Task ExecuteAsync(
        long leadId,
        string recipientEmail,
        string leadName,
        string productName,
        string? productPitch,
        DateTime callbackTime,
        string salesRepName
    )
    {
        return jobExecutor.ExecuteAsync(
            nameof(SendLeadInterestEmailJob),
            DistributedLockKeys.SendLeadInterestEmail(leadId),
            cancellationToken =>
                emailSender.SendAsync(
                    recipientEmail,
                    $"Thanks for your interest in {productName}",
                    BuildBody(leadName, productName, productPitch, callbackTime, salesRepName),
                    cancellationToken
                )
        );
    }

    private static string BuildBody(
        string leadName,
        string productName,
        string? productPitch,
        DateTime callbackTime,
        string salesRepName
    )
    {
        var pitchSection = string.IsNullOrWhiteSpace(productPitch)
            ? "I wanted to follow up with a short recap of what we discussed and why it may be a good fit for you."
            : productPitch.Trim();

        return $"""
            Dear {leadName},

            It was a pleasure to meet you. I am delighted to hear that you are interested in our {productName}.

            {pitchSection}

            As agreed, let's follow up on {callbackTime:MMMM d, yyyy 'at' HH:mm} and see how to proceed.

            Best regards,
            {salesRepName}
            """;
    }
}
