namespace SalesPlatform.Application.Abstractions;

public interface IJobMetrics
{
    void JobSucceeded();
    void JobFailed();
    void JobEnqueued();
}
