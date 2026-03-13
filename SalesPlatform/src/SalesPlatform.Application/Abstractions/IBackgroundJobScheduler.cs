using System.Linq.Expressions;

namespace SalesPlatform.Application.Abstractions;

public interface IBackgroundJobScheduler
{
    void Enqueue(Expression<Func<Task>> job);
    void Schedule(Expression<Func<Task>> job, TimeSpan delay);
}
