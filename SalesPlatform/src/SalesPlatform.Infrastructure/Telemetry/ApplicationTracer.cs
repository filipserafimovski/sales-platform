using System.Diagnostics;
using SalesPlatform.Application.Abstractions.Observability;

namespace SalesPlatform.Infrastructure.Telemetry;

public class ApplicationTracer : IApplicationTracer
{
    public Activity? StartCommand(object command)
    {
        var type = command.GetType();

        var activity = SalesPlatformSources.Application.StartActivity($"Command {type.Name}");

        if (activity is null)
        {
            return null;
        }

        activity.SetTag("cqrs.type", "command");
        activity.SetTag("cqrs.name", type.FullName);

        return activity;
    }

    public Activity? StartQuery(object query)
    {
        var type = query.GetType();

        var activity = SalesPlatformSources.Application.StartActivity($"Query {type.Name}");

        if (activity is null)
        {
            return null;
        }

        activity.SetTag("cqrs.type", "query");
        activity.SetTag("cqrs.name", type.FullName);

        return activity;
    }
}
