using Hangfire;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Infrastructure.Jobs;

public class BackgroundJobScheduler : IBackgroundJobScheduler
{
    public void Enqueue<TJob>()
        where TJob : class, IBackgroundJob
    {
        BackgroundJob.Enqueue<TJob>(job => job.ExecuteAsync());
    }

    public void Schedule<TJob>(TimeSpan delay)
        where TJob : class, IBackgroundJob
    {
        BackgroundJob.Schedule<TJob>(job => job.ExecuteAsync(), delay);
    }
}
