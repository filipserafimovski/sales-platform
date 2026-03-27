namespace SalesPlatform.Application.Abstractions.BackgroundJobs;

/// <summary>
/// Marker interface for all background jobs.
/// </summary>
public interface IBackgroundJob { }

/// <summary>
/// Jobs that require no parameters.
/// </summary>
public interface IPlainBackgroundJob : IBackgroundJob
{
    Task ExecuteAsync();
}
