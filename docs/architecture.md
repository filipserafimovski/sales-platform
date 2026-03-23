# System Architecture

This document explains the engineering decisions behind **Sales Platform**, detailing why multiple services exist, how responsibilities are separated, and why certain architectural patterns were chosen.  

Refer to the system diagram:  
![System Architecture](./diagrams/system-architecture.png)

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
  - Idempotent operations ensure safe retries  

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

---

## 4. MySQL as System of Record

- Primary relational database storing all entities (employees, leads, orders, analytics).  
- Supports complex queries and transactional consistency.  
- Worker and API share the same database but interact via **handwritten DAL** for precise control.  

---

## 5. Background Job Separation

- Heavy operations are **never executed synchronously** in the API.  
- Advantages:  
  - API stays responsive under load  
  - Jobs can be retried safely (idempotent)  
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

## 9. Idempotency Strategy

- All background jobs are designed to be **idempotent**.  
- Ensures safe retries in case of failures, service restarts, or duplicated job execution.  
- Example: Reassigning employees or clearing expired entries can be safely retried without side effects.  

---

## 10. Soft Delete Strategy

- Entities are **soft deleted** using a `DeletedAt` timestamp.  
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

This architecture allows the system to grow, scale, and remain maintainable while showcasing advanced backend engineering patterns.
