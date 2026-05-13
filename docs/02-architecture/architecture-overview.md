# System Architecture

This document explains the engineering decisions behind **Sales Platform**, detailing why multiple services exist, how responsibilities are separated, and why certain architectural patterns were chosen.  

Refer to the system diagram:  
![System Architecture](../diagrams/system-architecture.png)

---

## 1. Multi-Service Architecture

The platform is **modular and distributed**, composed of several Dockerized services:

| Service        | Responsibility |
|----------------|----------------|
| **API**        | HTTP API, authentication, business operations, Hangfire client |
| **Worker**     | Background job execution (Hangfire server) |
| **Orchestrator** | Recurring job scheduler (Hangfire client) |
| **MySQL**      | Primary relational database (system of record) |
| **Redis**      | Hangfire job storage, caching |
| **Migrator**   | Database migrations |
| **Seeder**     | Idempotent demo data insertion |
| **Observability stack** | Prometheus, Grafana, ELK (Elasticsearch + Logstash + Kibana), Jaeger |

**Rationale for multiple services:**

- **Separation of concerns:** API focuses on request handling; Worker handles heavy processing; Orchestrator schedules recurring tasks.  
- **Independent scaling:** Each service can scale according to load (e.g., multiple Worker instances can run jobs concurrently without affecting API responsiveness).  
- **Resilience:** Background processing failures don’t block API operations.  

---

## 2. API vs Worker vs Orchestrator

- **API Service:**  
  - Receives HTTP requests  
  - Handles authentication & authorization  
  - Enqueues background jobs via Hangfire (fire-and-forget)  
  - Never performs heavy work synchronously  

- **Worker Service:**  
  - Executes background jobs  
  - Reads from Redis job queue  
  - Recurring and bulk operations are written to be retry-friendly  

- **Orchestrator Service:**  
  - Schedules recurring jobs (e.g., leaderboard updates, monthly summaries)  
  - Enqueues jobs into Hangfire for Worker execution  
  - Keeps scheduling logic separate from API  

---

## 3. Redis as Hangfire Storage

- **Purpose:** Decouples job creation from execution.  
- **Benefits:**  
  - High throughput queueing  
  - Persistence and retry support  
  - Scales independently of API and Worker  

## 3.1. Caching Layer

- **Purpose:** Improves performance by storing frequently accessed data in Redis, reducing database load.  

- **What is cached:**  
  - Revenue analytics (by company, industry, sales rep, sales manager)  
  - Employee collections (all employees, employees by manager)  
  - Product collections  

- **Implementation:**  
  - `ICache` abstraction defines `GetAsync`, `SetAsync`, `RemoveAsync`, and `RemoveByPrefixAsync`.  
  - `RedisCache` implements `ICache` using `StackExchange.Redis`.  
  - `CacheKeys` centralizes cache key definitions to avoid collisions.  
  - `CacheExtensions.GetOrSetAsync` provides:
    - Fetch-from-cache or compute-and-set semantics
    - Locking to prevent cache stampede
    - TTL jitter to avoid thundering herd  

- **Test support:**  
  - `NoOpCache` allows running unit tests without a live Redis instance.  

- **Integration:**  
  - Handlers call `GetOrSetAsync` to cache query results.  
  - Cache invalidation can be implemented via Pub/Sub or direct key deletion.  

- **Benefits:**  
  - Reduces load on MySQL for expensive queries  
  - Demonstrates modern caching patterns in a small-scale, demo-friendly system

---

## 4. MySQL as System of Record

- Primary relational database storing all entities (employees, leads, orders, analytics).  
- Supports complex queries and transactional consistency.  
- Worker and API share the same database but interact via **handwritten DAL** for precise control.  

---

## 5. Background Job Separation

- Heavy or bulk operations are pushed to background jobs where the current workflow does not require a synchronous response.  
- Advantages:  
  - API stays responsive under load  
  - Main recurring and bulk jobs can be retried safely  
  - Horizontal scaling possible by adding more Worker instances  

---

## 6. Vertical Slice Architecture

- Features are organized **by domain feature**, not technical layer.  
- Each vertical slice contains:  
  - Commands / Queries  
  - DTOs  
  - Validation / Authorization  
  - Handlers  
  - Repository calls  

**Benefits:**  
- Business logic is isolated per feature  
- Easier to maintain and extend  
- Reduces accidental coupling across unrelated features  


---

## 7. Handwritten Data Access Layer (DAL)

- Direct SQL queries using `MySqlConnector`  
- **Why handwritten SQL instead of ORM:**  
  - Full control over query performance  
  - Precise transaction management  
  - Demonstrates deep understanding of relational operations  

---

## 8. Dispatcher vs MediatR

- **Custom dispatcher** routes commands and queries to handlers.  
- **Reasons for not using MediatR:**  
  - Avoids hidden framework behaviors  
  - Clear, interview-friendly demonstration of mediator pattern knowledge  
  - Easy to integrate authorization, validation, and transactions per feature  

---

## 9. Background Job Retry Strategy

- Main recurring and bulk application jobs are designed to be **retry-friendly**.  
- They use deterministic updates, bounded time windows, and Redis locks where duplicate execution would otherwise be risky.  

- **Distributed locking (Redis):**  
  - Application jobs that use `JobExecutor` acquire a **distributed lock in Redis** before execution.  
  - Prevents multiple workers from processing the same logical task concurrently.  
  - Provides **defense in depth** alongside deterministic job behavior.  
  - Locks are **time-bound (TTL)** to avoid deadlocks in case of worker crashes or network failures.  

- **Why both deterministic updates and locking:**  
  - Deterministic updates keep repeated runs predictable.  
  - Distributed locking minimizes the chance of concurrent duplicate execution.  
  - Together, they improve both **safety and efficiency** in a distributed environment.  

- Known exceptions are documented in the background jobs guide. Short-lived reviewer provisioning and credential/email-style workflows are demo operations, not examples of strict idempotency.

---

## 10. Soft Delete Strategy

- Most operational entities are **soft deleted** using `IsDeleted`; employees use `IsActive` for deactivation.  
- Preserves historical data for analytics, audits, and recovery.  
- Simplifies reporting and compliance enforcement.  

---

## 11. Migrator + Seeder Strategy

- **Migrator:** Applies database schema changes on startup.  
- **Seeder:** Inserts idempotent demo data after migration.  
- Ensures consistent environment for development, testing, and demonstration.  

---

### Summary

The architecture of Sales Platform is deliberately **modular, and scalable**, demonstrating:

- Distributed services  
- Background job orchestration  
- Feature-first organization (vertical slices)  
- Clean architecture principles  
- DDD patterns  
- Observability and monitoring support  

This is intentionally more architectural structure than a minimal implementation of the same product scope would strictly require. That tradeoff is deliberate: the project is designed both to deepen practical understanding of backend architecture and to showcase reviewer-visible breadth across distributed processing, operational visibility, and deployment discipline.

In other words, the system is not trying to be the smallest possible solution. It is trying to be a coherent, production-minded solution that makes the tradeoffs visible and explainable.
