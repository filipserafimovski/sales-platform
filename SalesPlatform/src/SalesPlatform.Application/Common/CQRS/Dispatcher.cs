using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Common.CQRS;

public class Dispatcher(IServiceProvider provider) : IDispatcher
{
    public async Task Send(ICommand command)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());

        dynamic handler = provider.GetRequiredService(handlerType);

        await handler.Handle((dynamic)command);
    }

    public async Task<TResult> Send<TResult>(ICommand<TResult> command)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
            command.GetType(),
            typeof(TResult)
        );

        dynamic handler = provider.GetRequiredService(handlerType);

        return await handler.Handle((dynamic)command);
    }

    public async Task<TResult> Send<TResult>(IQuery<TResult> query)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(
            query.GetType(),
            typeof(TResult)
        );

        dynamic handler = provider.GetRequiredService(handlerType);

        return await handler.Handle((dynamic)query);
    }
}
