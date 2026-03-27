using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;

namespace SalesPlatform.Application.Common.CQRS;

public class Dispatcher(IServiceProvider provider, IApplicationTracer tracer) : IDispatcher
{
    public Task Send(ICommand command, CancellationToken ct = default)
    {
        using var activity = tracer.StartCommand(command);

        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        dynamic handler = provider.GetRequiredService(handlerType);

        try
        {
            return handler.Handle((dynamic)command, ct);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            activity?.AddException(ex);
            throw;
        }
    }

    public Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        using var activity = tracer.StartCommand(command);

        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
            command.GetType(),
            typeof(TResult)
        );

        dynamic handler = provider.GetRequiredService(handlerType);

        try
        {
            return handler.Handle((dynamic)command, ct);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            activity?.AddException(ex);
            throw;
        }
    }

    public Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        using var activity = tracer.StartQuery(query);

        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(
            query.GetType(),
            typeof(TResult)
        );

        dynamic handler = provider.GetRequiredService(handlerType);

        try
        {
            return handler.Handle((dynamic)query, ct);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            activity?.AddException(ex);
            throw;
        }
    }
}
