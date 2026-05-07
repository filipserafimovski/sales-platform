# Architecture

System design, service boundaries, and backend patterns.

## Topics

1. [Overview](./architecture-overview.md) - services, boundaries, caching, data access, and tradeoffs
2. [Background Jobs](./background-jobs.md) - Hangfire topology, job types, idempotency, and retry behavior
3. [Business Rules](./business-rules.md) - lead, follow-up, order, discount, commission, and access rules
4. [CQRS Dispatcher](./cqrs-dispatcher.md) - custom dispatcher, vertical slices, handlers, and repository strategy
5. [Tenant Isolation](./tenant-isolation.md) - reviewer database routing, tenant-bound auth, Redis namespacing, and cleanup
