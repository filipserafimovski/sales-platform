# Architecture

System design, service boundaries, and backend patterns.

## Topics

1. [Overview](./architecture-overview.md) - services, boundaries, caching, data access, and tradeoffs
2. [Background Jobs](./background-jobs.md) - Hangfire topology, job types, idempotency, and retry behavior
3. [Background Job Internals](./background-job-internals.md) - scheduler abstraction, expression jobs, executor, locks, and tenant propagation
4. [Business Rules](./business-rules.md) - lead, follow-up, order, discount, commission, and access rules
5. [CQRS Dispatcher](./cqrs-dispatcher.md) - custom dispatcher, vertical slices, handlers, and repository strategy
6. [Dispatcher Internals](./dispatcher-internals.md) - runtime handler resolution, tracing, and `dynamic` invocation
7. [Authentication and Authorization](./authentication-and-authorization.md) - JWT, BCrypt, current user, guards, and tenant-bound tokens
8. [Caching](./caching.md) - Redis cache storage, local cache-fill locks, invalidation, and distributed locks
9. [Tenant Isolation](./tenant-isolation.md) - reviewer database routing, tenant-bound auth, Redis namespacing, and cleanup
