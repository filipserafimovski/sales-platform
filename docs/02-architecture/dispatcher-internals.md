# Dispatcher Internals

SalesPlatform uses a small custom dispatcher instead of MediatR. This document describes how it resolves handlers and why the implementation uses runtime generic type construction.

For the conceptual CQRS overview, see [`cqrs-dispatcher.md`](./cqrs-dispatcher.md).

## Dispatcher Contracts

The dispatcher contracts live in:

- `SalesPlatform/src/SalesPlatform.Application/Abstractions/CQRS/IDispatcher.cs`

There are three request shapes:

| Request Type | Handler Type | Use Case |
| --- | --- | --- |
| `ICommand` | `ICommandHandler<TCommand>` | Write operation with no return value |
| `ICommand<TResult>` | `ICommandHandler<TCommand, TResult>` | Write operation that returns a result |
| `IQuery<TResult>` | `IQueryHandler<TQuery, TResult>` | Read operation |

Controllers and jobs send commands/queries to the dispatcher. Handlers own business behavior.

## Runtime Handler Resolution

The implementation is:

- `SalesPlatform/src/SalesPlatform.Application/Common/CQRS/Dispatcher.cs`

For a command with a return value, the dispatcher builds the closed handler type at runtime:

```csharp
var handlerType = typeof(ICommandHandler<,>).MakeGenericType(
    command.GetType(),
    typeof(TResult)
);
```

If the command is `CreateProductCommand` and `TResult` is `long`, this produces:

```csharp
ICommandHandler<CreateProductCommand, long>
```

The dispatcher then resolves that handler from dependency injection and calls `Handle`.

## Why `dynamic` Is Used

The dispatcher receives commands and queries through interface types, but the concrete handler method expects the concrete request type.

`dynamic` defers method binding until runtime:

```csharp
dynamic handler = provider.GetRequiredService(handlerType);
return handler.Handle((dynamic)command, ct);
```

This avoids a large switch statement or hand-maintained registry while keeping controller code simple.

## Tracing and Error Recording

Each dispatch starts an application tracing activity through `IApplicationTracer`.

If a handler throws, the dispatcher marks the activity as failed, records the exception, and rethrows. It does not translate domain errors; exception mapping is handled by API middleware.

## Tradeoffs

Benefits:

- Thin controllers.
- Same command/query path for HTTP and background jobs.
- Central tracing hook for all dispatched work.
- No dependency on MediatR.
- Clear vertical slice structure.

Costs:

- Missing handlers fail at runtime.
- Runtime generic construction is less obvious than direct injection.
- `dynamic` hides compile-time binding at the dispatch call site.

This is an intentional review-friendly implementation of the mediator pattern, not a claim that custom dispatchers are universally preferable to MediatR.

