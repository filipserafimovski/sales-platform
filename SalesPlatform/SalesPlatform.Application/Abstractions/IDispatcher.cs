namespace SalesPlatform.Application.Abstractions;

public interface IDispatcher
{
    Task Send(ICommand command);

    Task<TResult> Send<TResult>(ICommand<TResult> command);

    Task<TResult> Send<TResult>(IQuery<TResult> query);
}

public interface ICommand { }

public interface ICommand<TResult> { }

public interface IQuery<TResult> { }

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task Handle(TCommand command);
}

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command);
}

public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query);
}
