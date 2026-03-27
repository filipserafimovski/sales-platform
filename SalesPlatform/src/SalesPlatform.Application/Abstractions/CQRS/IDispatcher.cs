namespace SalesPlatform.Application.Abstractions.CQRS;

public interface IDispatcher
{
    Task Send(ICommand command, CancellationToken cancellationToken = default);

    Task<TResult> Send<TResult>(
        ICommand<TResult> command,
        CancellationToken cancellationToken = default
    );

    Task<TResult> Send<TResult>(
        IQuery<TResult> query,
        CancellationToken cancellationToken = default
    );
}

public interface ICommand { }

public interface ICommand<TResult> { }

public interface IQuery<TResult> { }

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task Handle(TCommand command, CancellationToken cancellationToken);
}

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken cancellationToken);
}
