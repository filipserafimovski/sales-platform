namespace SalesPlatform.Application.Abstractions;

public interface IBackgroundJob
{
    Task ExecuteAsync();
}
