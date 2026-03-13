using System.Linq.Expressions;

namespace SalesPlatform.Application.Abstractions;

public interface IBackgroundJobScheduler
{
    void Enqueue<TJob>()
        where TJob : class, IBackgroundJob;

    void Schedule<TJob>(TimeSpan delay)
        where TJob : class, IBackgroundJob;
}
