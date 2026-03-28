namespace SalesPlatform.Application.Abstractions.Locking;

public interface IDistributedLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan expiry,
        CancellationToken cancellationToken
    );
}
