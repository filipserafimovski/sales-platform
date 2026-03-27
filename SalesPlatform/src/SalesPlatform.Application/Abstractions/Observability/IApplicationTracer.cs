using System.Diagnostics;

namespace SalesPlatform.Application.Abstractions.Observability;

public interface IApplicationTracer
{
    Activity? StartCommand(object command);
    Activity? StartQuery(object query);
}
