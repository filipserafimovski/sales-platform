using System.Linq.Expressions;

namespace SalesPlatform.Application.Abstractions.BackgroundJobs;

public interface IBackgroundJobScheduler
{
    void Enqueue<TJob>()
        where TJob : class, IPlainBackgroundJob;

    void Schedule<TJob>(TimeSpan delay)
        where TJob : class, IPlainBackgroundJob;

    void Enqueue<TJob>(Expression<Func<TJob, Task>> job)
        where TJob : IBackgroundJob;

    void Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay)
        where TJob : IBackgroundJob;
}
