using System.Diagnostics;

namespace SalesPlatform.Application.Abstractions;

public interface IApplicationTracer
{
    Activity? StartCommand(object command);
    Activity? StartQuery(object query);
}
