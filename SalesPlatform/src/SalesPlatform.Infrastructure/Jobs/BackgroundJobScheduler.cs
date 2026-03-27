using System.Linq.Expressions;
using Hangfire;
using SalesPlatform.Application.Abstractions.BackgroundJobs;

namespace SalesPlatform.Infrastructure.Jobs;

public class BackgroundJobScheduler : IBackgroundJobScheduler
{
    public void Enqueue<TJob>()
        where TJob : class, IPlainBackgroundJob
    {
        BackgroundJob.Enqueue<TJob>(job => job.ExecuteAsync());
    }

    public void Schedule<TJob>(TimeSpan delay)
        where TJob : class, IPlainBackgroundJob
    {
        BackgroundJob.Schedule<TJob>(job => job.ExecuteAsync(), delay);
    }

    public void Enqueue<TJob>(Expression<Func<TJob, Task>> job)
        where TJob : IBackgroundJob
    {
        BackgroundJob.Enqueue(job);
    }

    public void Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay)
        where TJob : IBackgroundJob
    {
        BackgroundJob.Schedule(job, delay);
    }
}
