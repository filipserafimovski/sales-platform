# Background Job Internals

This document covers the implementation details behind SalesPlatform background jobs: Hangfire scheduling, expression-based enqueueing, job execution wrapping, distributed locks, and tenant propagation.

For the higher-level topology, see [`background-jobs.md`](./background-jobs.md).

## Runtime Roles

| Service | Responsibility |
| --- | --- |
| API | Enqueues fire-and-forget jobs through `IBackgroundJobScheduler` |
| Worker | Runs the Hangfire server and executes queued jobs |
| Orchestrator | Registers recurring job schedules on startup |
| Redis | Stores Hangfire job state, queues, retries, and schedule metadata |

Relevant anchors:

- `SalesPlatform/src/SalesPlatform.API/Program.cs`
- `SalesPlatform/src/SalesPlatform.Worker/Program.cs`
- `SalesPlatform/src/SalesPlatform.Orchestrator/RecurringJobRegistrar.cs`
- `SalesPlatform/src/SalesPlatform.Infrastructure/Jobs/HangfireSetup.cs`

## Scheduler Abstraction

Application code depends on `IBackgroundJobScheduler`, not directly on Hangfire:

- `SalesPlatform/src/SalesPlatform.Application/Abstractions/BackgroundJobs/IBackgroundJobScheduler.cs`
- `SalesPlatform/src/SalesPlatform.Infrastructure/Jobs/BackgroundJobScheduler.cs`

The abstraction supports two job shapes:

- Plain jobs with `ExecuteAsync()`
- Parameterized jobs described by `Expression<Func<TJob, Task>>`

Parameterized jobs use expression trees because Hangfire needs to inspect the job type, method, and arguments, then serialize that invocation into Redis for later execution.

Example:

```csharp
scheduler.Enqueue<ReassignEmployeesJob>(job =>
    job.ExecuteAsync(request.FromManagerId, request.ToManagerId)
);
```

This stores a durable instruction to resolve `ReassignEmployeesJob` later and call `ExecuteAsync` with the captured IDs.

## Job Interfaces

Background job marker interfaces live in:

- `SalesPlatform/src/SalesPlatform.Application/Abstractions/BackgroundJobs/IBackgroundJob.cs`

`IBackgroundJob` marks a class as a job. `IPlainBackgroundJob` adds a parameterless `ExecuteAsync()` contract for jobs that do not need runtime arguments.

## JobExecutor

Most application jobs delegate execution through `JobExecutor`:

- `SalesPlatform/src/SalesPlatform.Application/Jobs/Helpers/JobExecutor.cs`

`JobExecutor` centralizes cross-cutting job behavior:

- Creates a timeout token.
- Acquires a Redis distributed lock for the logical job.
- Skips execution if another worker owns the lock.
- Runs the supplied action.
- Records success/failure metrics.
- Logs success/failure.
- Rethrows failures so Hangfire can apply retry behavior.

Jobs remain thin entry points. Business behavior is still implemented by application handlers reached through the dispatcher.

## Distributed Locking

The distributed lock implementation is:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Locking/RedisDistributedLock.cs`

It uses Redis `SET NX` with an expiration and releases through a compare-and-delete Lua script. This protects against overlapping logical jobs across workers, retries, or recurring schedules.

The lock is not a cache stampede lock. Cache-fill coordination uses a separate in-process mechanism documented in [`caching.md`](./caching.md).

## Dispatcher Use Inside Jobs

Job classes call commands or queries through `IDispatcher` rather than reaching into repositories directly.

Example:

- `SalesPlatform/src/SalesPlatform.Application/Jobs/ReassignEmployeesJob.cs`

This keeps the application flow consistent:

```text
Job -> command/query -> handler -> repositories/unit of work
```

Handlers remain the owner of validation, authorization rules, transactions, cache invalidation, and domain behavior.

## Tenant Propagation

Reviewer jobs may be enqueued during a tenant-scoped HTTP request. Because Hangfire executes later outside the original request, tenant context must be persisted with the job.

`TenantJobFilter` captures the current tenant session ID when creating a job and restores tenant context before the worker performs the job:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Jobs/TenantJobFilter.cs`

This ensures reviewer-scoped jobs use the correct tenant database and Redis namespace.

## Retry and Idempotency

Hangfire provides durable execution and retries. It does not guarantee exactly-once business effects.

Application jobs must still be designed for:

- Retry tolerance.
- Overlap prevention where needed.
- Deterministic SQL updates.
- Safe report and email behavior.
- Observable failures.

Known exceptions and caveats are summarized in [`background-jobs.md`](./background-jobs.md).

