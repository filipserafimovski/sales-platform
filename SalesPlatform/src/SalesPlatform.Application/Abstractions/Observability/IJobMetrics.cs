namespace SalesPlatform.Application.Abstractions.Observability;

public interface IJobMetrics
{
    void JobSucceeded();
    void JobFailed();
    void JobEnqueued();
}
