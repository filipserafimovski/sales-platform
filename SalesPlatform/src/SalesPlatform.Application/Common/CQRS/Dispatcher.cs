using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Common.CQRS;

public class Dispatcher(IServiceProvider provider) : IDispatcher
{
    public Task Send(ICommand command, CancellationToken ct = default)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        dynamic handler = provider.GetRequiredService(handlerType);

        return handler.Handle((dynamic)command, ct);
    }

    public Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
            command.GetType(),
            typeof(TResult)
        );
        dynamic handler = provider.GetRequiredService(handlerType);

        return handler.Handle((dynamic)command, ct);
    }

    public Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(
            query.GetType(),
            typeof(TResult)
        );
        dynamic handler = provider.GetRequiredService(handlerType);

        return handler.Handle((dynamic)query, ct);
    }
}
