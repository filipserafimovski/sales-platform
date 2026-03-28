namespace SalesPlatform.Application.Abstractions.BackgroundJobs;

public interface IJobExecutor
{
    Task ExecuteAsync(
        string jobName,
        string lockKey,
        Func<CancellationToken, Task> action,
        TimeSpan? timeout = null
    );
}
