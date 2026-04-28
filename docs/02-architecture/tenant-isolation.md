# Tenant Isolation

This document explains the practical multitenancy model used for reviewer sessions.

It is intentionally generic in the codebase: the reviewer flow is just the public entry point into a request-scoped tenant isolation layer.

## Model

The system uses database-per-tenant isolation for reviewer sessions.

Each reviewer session gets:

- a unique session id
- a dedicated MySQL database
- a dedicated Redis namespace prefix
- generated admin, manager, and sales rep credentials
- a TTL and cleanup lifecycle

This is intentionally pragmatic for a single VPS deployment. It avoids redesigning the full application around shared-table tenancy while still giving strong reviewer isolation.

## Request Routing

HTTP requests become tenant-aware through a session header:

- `X-Tenant-Session-Id`

The routing path is:

1. The frontend stores the active reviewer session id.
2. The frontend sends `X-Tenant-Session-Id` with reviewer-scoped API requests.
3. `TenantResolutionMiddleware` resolves the reviewer session into a tenant context.
4. `TenantAwareDbConnectionFactory` swaps the database name in the MySQL connection string for that request.

If no tenant session header is present, the application uses the default `sales_platform` database.

## Authentication Binding

Reviewer logins are tied to tenant routing in two ways:

1. The login request itself is routed to the tenant database through `X-Tenant-Session-Id`.
2. The issued JWT includes the tenant session claim, and later authenticated requests must match that same tenant session.

This prevents a token issued in one reviewer database from being replayed against another reviewer database.

## Redis Isolation

Redis remains a shared instance, but tenant-sensitive keys are namespaced.

The namespace shape is:

- `salesplatform:tenant:<session-id>:...`

This is used for:

- cache keys
- distributed lock keys
- other Redis-backed identifiers that would otherwise collide across reviewer sessions

Cleanup deletes keys by tenant namespace pattern before removing the reviewer session record.

## Background Jobs

Background jobs do not naturally inherit HTTP request context, so reviewer tenant context is propagated explicitly.

`TenantJobFilter`:

- captures the active tenant session when a job is enqueued
- stores it in Hangfire job parameters
- restores it before the worker executes the job
- clears it after execution

That keeps background work pinned to the correct tenant database.

## Provisioning Lifecycle

Reviewer provisioning reuses the existing tools instead of reimplementing schema and data setup:

1. Create tenant database.
2. Grant the app user access to that database.
3. Run the existing database migrator against the tenant database.
4. Run the existing data seeder against the tenant database with generated credentials.
5. Mark the reviewer session as ready.

If provisioning fails, the reviewer session is marked failed and the error is surfaced to the public landing page.

## Cleanup Lifecycle

Expired reviewer sessions are cleaned by a recurring Hangfire job.

Cleanup removes:

- tenant-scoped Redis keys
- the tenant MySQL database
- the reviewer session control-plane record

The recurring cleanup job runs every 5 minutes.

## Tradeoffs

This design is intentionally not a generalized SaaS multitenancy platform.

Chosen tradeoffs:

- database-per-reviewer is heavier than row-level tenancy, but much safer for short-lived public review sessions
- Redis is shared, but namespaced, which is much simpler than provisioning Redis per reviewer
- the default development and operational database remains intact, which keeps the existing local Rider workflow unchanged
- cleanup is periodic, not immediate, because a 5-minute recurring job is operationally simple and good enough for a single VPS
