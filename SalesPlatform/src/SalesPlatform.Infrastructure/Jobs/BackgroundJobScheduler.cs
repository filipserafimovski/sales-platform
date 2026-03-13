using System.Linq.Expressions;
using Hangfire;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Infrastructure.Jobs;

public class BackgroundJobScheduler : IBackgroundJobScheduler
{
    public void Enqueue(Expression<Func<Task>> job)
    {
        BackgroundJob.Enqueue(job);
    }

    public void Schedule(Expression<Func<Task>> job, TimeSpan delay)
    {
        BackgroundJob.Schedule(job, delay);
    }
}
