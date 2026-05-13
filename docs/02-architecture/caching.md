# Caching

SalesPlatform uses Redis for shared cache storage, tenant-aware key namespacing, Hangfire state, and distributed locks. Query cache-fill coordination is local to each API process.

## Cache Abstraction

Application handlers depend on `ICache`:

- `SalesPlatform/src/SalesPlatform.Application/Abstractions/Caching/ICache.cs`

The Redis implementation is:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Redis/RedisCache.cs`

Handlers use `GetAsync`, `SetAsync`, `RemoveAsync`, and `RemoveByPrefixAsync` instead of directly using StackExchange.Redis.

## Key Namespacing

Redis keys are formatted by:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Tenancy/TenantRedisKeyFormatter.cs`

The key shape is:

```text
salesplatform:{tenant-or-global-namespace}:{cache-key}
```

If no tenant context exists, the namespace is `global`. Reviewer sessions use tenant-specific namespaces so cache data, lock keys, and reviewer cleanup do not collide across sessions.

## Get-Or-Set Pattern

Most cached query handlers use:

- `SalesPlatform/src/SalesPlatform.Application/Common/Caching/CacheExtensions.cs`

The flow is:

1. Acquire a local per-key `SemaphoreSlim`.
2. Check Redis.
3. Return the cached value on hit.
4. Fetch from the database on miss.
5. Store the result with TTL plus small jitter.
6. Release the local lock.

The local lock prevents duplicate database work inside one API process. It is not a distributed lock across API instances.

## Cached Reads

Cached reads include:

- Product list pages.
- Employee list pages.
- No-call-list pages.
- Revenue analytics views.

Representative handlers:

- `SalesPlatform/src/SalesPlatform.Application/Products/Handlers/GetAllProductsHandler.cs`
- `SalesPlatform/src/SalesPlatform.Application/Employees/Handlers/GetAllEmployeesHandler.cs`
- `SalesPlatform/src/SalesPlatform.Application/NoCallList/Handlers/GetNoCallListHandler.cs`
- `SalesPlatform/src/SalesPlatform.Application/Analytics/Handlers/GetRevenueByCompanyHandler.cs`

Cache keys include inputs that affect the response: page, page size, search, sort, role scope, manager scope, and date ranges.

## Invalidation

Writes explicitly invalidate affected cache prefixes. Shared helpers live in:

- `SalesPlatform/src/SalesPlatform.Application/Common/HandlerHelpers.cs`

Examples:

- Product writes invalidate product list keys.
- Employee writes invalidate employee collection keys.
- Order item writes invalidate revenue analytics keys.
- No-call-list mutations invalidate no-call-list keys.

The strategy favors correctness and simple invalidation over highly granular cache updates.

## Distributed Locks Are Separate

The Redis distributed lock implementation is:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Locking/RedisDistributedLock.cs`

It uses Redis `SET NX` with a TTL and guarded delete. This lock is used by job execution, not by normal query cache fills.

The distinction:

| Mechanism | Scope | Used For |
| --- | --- | --- |
| `CacheExtensions` local semaphore | One process | Avoid duplicate cache fills inside one API instance |
| `RedisDistributedLock` | All services sharing Redis | Avoid overlapping logical background jobs |

## Operational Notes

Redis is required in the deployed stack because it backs cache storage, Hangfire, locks, and reviewer Redis namespaces.

Prefix invalidation scans matching keys and deletes them. This is suitable for the current keyspace size but should be monitored if Redis key count grows significantly.

