# Sales Platform

![.NET](https://img.shields.io/badge/.NET-10-blue)
![MySQL](https://img.shields.io/badge/MySQL-Database-yellow)
![Redis](https://img.shields.io/badge/Redis-Cache-red)
![Hangfire](https://img.shields.io/badge/Hangfire-Background_Jobs-purple)
![Docker](https://img.shields.io/badge/Docker-Containerized-blue)
![Prometheus](https://img.shields.io/badge/Prometheus-Metrics-orange)
![Jaeger](https://img.shields.io/badge/Jaeger-Tracing-green)

---

## 🚀 TL;DR

A distributed sales management backend built with .NET 10, demonstrating:

- Clean Architecture
- Domain Driven Design (DDD)
- Vertical Slices Architecture
- Distributed background processing
- Pragmatic database-per-tenant reviewer isolation
- Public reviewer environment provisioning with Cloudflare Turnstile
- Compact shadcn/ui reviewer workspace for the browser demo
- Full observability
- Analytics pipelines and leaderboards

The system tracks the full sales lifecycle — from lead creation and follow-ups to order placement, revenue tracking, and performance analytics — while automating reporting and leaderboard calculations via background jobs.

---

## Project Overview

Sales Platform models a real-world sales organization with employees, managers, leads, follow-ups, orders, and analytics. It includes automated data aggregation, leaderboards, reporting, and compliance enforcement via a No-Call List.

This project is designed as a modular distributed backend system, not a simple CRUD application, and focuses on architecture, scalability, and operational visibility.

The architecture is intentionally more structured than a minimal implementation would strictly require for this scope. That tradeoff is deliberate: the project is meant both as a learning vehicle and as a reviewer-facing demonstration of technical breadth across backend design, background processing, observability, and deployment operations.

I created this for multiple reasons:
- To deepen my understanding of system modelling
- To demonstrate that I'm capable of designing a production-grade backend architecture
- It's the tool I needed back at my first job as a cold-call sales executive

---

## System Architecture

The platform consists of multiple services running in Docker:

| Service        | Responsibility |
|----------------|----------------|
| API            | HTTP API, authentication, business operations, Hangfire client |
| Worker         | Background job processing (Hangfire server) |
| Orchestrator   | Recurring job scheduler (Hangfire client) |
| MySQL          | Primary relational database |
| Redis          | Hangfire job storage, caching |
| Migrator       | Database migrations |
| Seeder         | Demo data seeding |
| Prometheus     | Metrics collection |
| Grafana        | Metrics dashboards |
| Jaeger         | Distributed tracing |
| Elasticsearch  | Log storage |
| Logstash       | Ingests, parses, and forwards logs to Elasticsearch |
| Kibana         | Log visualization |

This separation powers the distributed background processing below.

---

## Reviewer Access

The public deployment exposes a reviewer landing page that provisions a fresh, isolated environment on demand.

- Cloudflare Turnstile gates reviewer session creation
- Each reviewer session gets its own MySQL database
- The existing migrator and seeder are reused for environment bootstrap
- Generated admin, manager, and sales rep credentials are shown in the UI
- Reviewer environments expire automatically and are cleaned up in the background

This is implemented as a pragmatic multitenancy layer on top of the existing system rather than a full redesign around shared-table tenancy.

More details:

- `/docs/01-getting-started/reviewer-demo.md`
- `/docs/02-architecture/tenant-isolation.md`

---

## Background Processing

The system uses Hangfire for asynchronous and scheduled background processing.

### Job Types

| Type                 | Trigger |
|----------------------|--------|
| Fire-and-forget jobs | API endpoints |
| Recurring jobs       | Orchestrator service |

### Example Jobs

| Job                          | Description |
|-------------------------------|------------|
| Clear Inactive Leads          | Marks stale leads as Lost |
| Clear Expired No-Call Entries | Removes expired compliance restrictions |
| Generate Monthly Summary      | Aggregates monthly analytics |
| Update Quarterly Leaderboard  | Updates revenue leaderboard |
| Reassign Employees            | Bulk reassignment |
| Generate Activity Report      | CSV report generation |

All jobs are designed to be idempotent and safe to retry.

More details are available in `/docs/02-architecture/background-jobs.md`.

---

## Background Job Topology

- API and Orchestrator are Hangfire clients (they enqueue jobs)
- Worker is the Hangfire server (it executes jobs)
- Redis is used as Hangfire job storage
- MySQL is the system of record

**Key concept:**

The API never performs heavy work synchronously.  
Heavy operations are enqueued as background jobs and executed by the Worker service.

This keeps the API responsive and allows the system to scale background processing independently.

---

## Engineering Highlights

This project intentionally demonstrates real-world backend engineering patterns:

- Clean Architecture
- Domain Driven Design (DDD)
- Vertical Slice Architecture
- CQRS (Command Query Responsibility Segregation)
- Custom dispatcher (handwritten MediatR-style mediator)
- Handwritten data access layer using MySqlConnector and raw SQL (no ORM)
- Distributed background processing with Hangfire
- Recurring job orchestration service
- Idempotent background jobs
- Analytics materialization (monthly summaries, quarterly leaderboard)
- Structured logging pipeline (Serilog > Logstash > Elasticsearch > Kibana)
- Metrics collection (Prometheus > Grafana)
- Distributed tracing (OpenTelemetry > Jaeger)
- Containerized infrastructure (Docker Compose)
- Database migrator and idempotent data seeder
- Soft deletion strategy
- Role-based authorization and analytics access guards
- Compliance enforcement via No-Call List
- Order locking with owner/admin unlock rules and locked line-item protection
- Request-scoped tenant routing with tenant-bound JWTs
- Shared Redis with tenant-aware cache and lock namespacing
- Automated reviewer environment provisioning and TTL cleanup

---

## Key Engineering Decisions

- **No ORM (handwritten MySQL Data Access Layer)**  
  Provides full control over queries, performance, and SQL optimization, and demonstrates understanding of how data access works under the hood.

- **Custom dispatcher instead of MediatR**  
  To demonstrate understanding of the mediator pattern and avoid framework abstraction hiding core behavior.

- **Separate Worker service**  
  Enables independent scaling of background processing.

- **Orchestrator service for scheduling**  
  Keeps recurring job logic isolated from API.

- **Idempotent jobs**  
  Ensures safe retries in distributed systems.

---

## Application Architecture (CQRS & Vertical Slices)

The application layer is organized using Vertical Slice Architecture combined with CQRS.

Each feature contains its own:

- Commands / Queries
- Handlers
- DTOs
- Validation / Authorization guards
- Repository calls

Controllers do not call repositories directly — they communicate through a custom dispatcher, which routes commands and queries to their respective handlers.

### Flow

```text
HTTP Request
     |
 Controller
     |
 Dispatcher
     |
 Command / Query Handler
     |
 Repository (handwritten SQL)
     |
   MySQL
```

This structure keeps business logic isolated per feature and makes the system easier to maintain, test, and extend.

More details are available in `/docs/02-architecture/cqrs-dispatcher.md`.

---

## Observability

The platform includes a full observability stack covering the three pillars:

| Pillar  | Tool |
|--------|------|
| Logs   | Serilog + Logstash + Elasticsearch + Kibana |
| Metrics| Prometheus + Grafana |
| Traces | OpenTelemetry + Jaeger |

### Logging

Applications use `ILogger` with Serilog to produce structured JSON logs, which are sent to Logstash, stored in Elasticsearch, and visualized in Kibana.

### Metrics

Applications expose `/metrics` endpoints scraped by Prometheus, with dashboards in Grafana.

### Tracing

OpenTelemetry is used to collect distributed traces across API and Worker services, visualized in Jaeger.

More details are available in `/docs/04-observability/observability.md`.

---

## Running the System

### 1. Environment Setup

```bash
cp .env.example .env
```

Fill in required values:

- MySQL password
- JWT signing key
- Redis connection
- Reports path
- Seed admin email/password (optional local overrides)

---

### Compose Files

This repository uses different Docker Compose files for different purposes:

- `docker-compose.yml` – local full-stack development
- `docker-compose.test.yml` – isolated test execution
- `docker-compose.hetzner.yml` – single-VPS public demo deployment

---

### 2. Start the System

```bash
docker compose up --build
```

This starts:

- MySQL
- Redis
- Migrator (runs and exits)
- Seeder (runs and exits)
- API
- Worker
- Orchestrator
- Prometheus
- Grafana
- Elasticsearch
- Kibana
- Jaeger

---

### 2.1. Hetzner / Public Demo Deployment

For a minimal public-demo stack, use the dedicated deployment files instead of the development compose:

```bash
cp .env.hetzner.example .env.hetzner
docker compose --env-file .env.hetzner -f docker-compose.hetzner.yml up --build -d
```

For the real VPS deployment, set `VITE_API_URL=/api` in `.env.hetzner` so the browser calls the API through Nginx on the same public origin.

Reviewer session provisioning on the VPS also requires:

```env
SALESPLATFORM_REVIEWER_ADMIN_CONNECTION=Server=mysql;Port=3306;User ID=root;Password=...;Database=mysql
SALESPLATFORM_TURNSTILE_SECRET_KEY=...
VITE_TURNSTILE_SITE_KEY=...
SALESPLATFORM_REVIEWER_PROVISIONING_RATE_LIMIT_PER_MINUTE=5
```

The provisioning connection must be able to `CREATE DATABASE` and `DROP DATABASE`. On this single-VPS stack, using the MySQL root account is the pragmatic choice.

These settings are not needed for the normal local Rider workflow. Local development can stay on one seeded database by starting only MySQL and Redis, then running migrator, seeder, API, worker, and orchestrator directly from the IDE.

This deployment is intentionally limited to:

- MySQL
- Migrator
- Seeder
- Redis
- API
- UI
- Worker
- Orchestrator

It binds the API to `127.0.0.1:5000` and the UI to `127.0.0.1:5173` for use behind a reverse proxy and keeps MySQL/Redis off public host ports.

The public-demo stack intentionally excludes the full observability toolchain to keep the VPS footprint small. Prometheus, Grafana, Jaeger, Elasticsearch, Logstash, and Kibana remain part of the local development stack.

For local verification of the stripped-down demo stack:

```bash
curl -i http://127.0.0.1:5000/health
curl -i http://127.0.0.1:5173/health
```

The base seeded accounts still exist in the default `sales_platform` database, but the public reviewer flow now provisions a fresh isolated database per reviewer session. Reviewers do not need static credentials up front:

1. Open the public landing page.
2. Pass Cloudflare Turnstile.
3. Wait for the reviewer session to become ready.
4. Copy one of the generated credentials shown on-screen.
5. Enter the workspace before the one-hour TTL expires.

### Reviewer Walkthrough

If you are opening the live demo for the first time, provision a reviewer session from the public landing page, then follow the role-specific path below with one of the generated accounts.

#### Admin

Use the admin account to review the full breadth of the system.

Suggested path:

1. Open **Overview** to inspect the global analytics, leaderboard, and summary cards.
2. Open **Team** and use **Focus workspace** on a sales manager, then on a sales rep.
3. Open **Leads** to inspect pipeline state, ownership, and status transitions.
4. Open **Follow-Ups** to review pending work, due-today behavior, and teammate delegation.
5. Open **Orders** to inspect role-scoped revenue and conversion activity.
6. Open **Archive** to review admin-only restore and permanent deletion controls for archived records.
7. Open **Reports** to request and retrieve an activity report.

What this demonstrates:

- role-aware access control
- global vs scoped analytics
- lead lifecycle and follow-up rules
- asynchronous background report generation

#### Sales Manager

Use the manager account to review team-scoped behavior.

Suggested path:

1. Open **Overview** to inspect manager-level analytics.
2. Open **Team** to review direct reports.
3. Use **Focus workspace** on one of the sales reps.
4. Open **Leads**, **Follow-Ups**, and **Orders** to inspect direct-report data.
5. Open **Reports** to request a report for a rep on your team.

What this demonstrates:

- manager-scoped visibility
- direct-report access boundaries
- team performance oversight
- delegated operational workflows

#### Sales Representative

Use the sales rep account to review the day-to-day operational workflow.

Suggested path:

1. Open **Overview** to inspect your current workload and due-today follow-ups.
2. Open **Leads** to review assigned opportunities.
3. Create or update a **Follow-Up** on an open lead.
4. Convert a lead to **Won**, create an **Order**, and add **Order Items**.
5. Open **Reports** to request your own activity report.

What this demonstrates:

- self-scoped operational access
- lead progression
- follow-up-driven workflow
- order creation and revenue generation

### Workspace At A Glance

If you are reviewing the live demo for the first time, these are the main workspace areas and why they exist:

- **Overview**: business and workload snapshot for the current role or focused employee context.
- **Team**: organizational drilldown; admins see managers and reps, managers see their own team, sales reps do not see it.
- **Leads**: the main pipeline surface for changing lead status, inspecting detail, scheduling follow-ups, and converting won leads into orders.
- **Follow-Ups**: prevents missed callbacks and missed sales opportunities by surfacing due-today and pending work.
- **Orders**: audit trail of conversions and revenue contribution, including line-item add/delete, bulk clear, and owner/admin order locking.
- **Products**: quick product lookup, plus admin-side catalog management.
- **Companies**: context on where business already exists and where more leads may be worth finding.
- **No-Call List**: compliance protection for contacts or companies that should not be contacted.
- **Archive**: admin-only cleanup surface for restoring soft-deleted records or permanently deleting archived data.
- **Reports**: asynchronously generated CSV activity reports used for review, oversight, and coaching.

The expanded browser-level explanation lives in [`docs/01-getting-started/user-guide.md`](docs/01-getting-started/user-guide.md).

---

### 3. Access Tools

| Tool        | URL |
|-------------|-----|
| API         | http://localhost:5000 |
| Grafana     | http://localhost:3000 |
| Kibana      | http://localhost:5601 |
| Jaeger      | http://localhost:16686 |
| Prometheus  | http://localhost:9090 |

**Note 1:** The table above describes the full local development stack from `docker-compose.yml`. The public-demo Hetzner stack serves the SPA and API behind Nginx instead of exposing the observability tools publicly.

**Note 2:** Any reports you generate will be saved in the reports volume, the contents of which you can browse by mounting the volume on an Alpine container by running:
```bash
docker run --rm -v reports_data:/reports alpine ls /reports
```

---

## Demo Data

The system includes:

- Database migrator (runs on startup)
- Idempotent data seeder (runs after migrations)
- Seeder inserts demo employees, companies, leads, orders, and analytics data
- The first seeded admin, manager, and sales rep accounts can be standardized through env vars for reviewer demos

If you need to reset the database:

```bash
docker volume rm salesplatform_mysql_data
docker compose up --build
```

---

## Running Tests

The project includes unit tests and integration tests. Integration tests run against a real MySQL database using Docker.

### Run Tests

```bash
docker compose -f docker-compose.test.yml up --build
docker compose -f docker-compose.test.yml down -v
```

This will:
1. Start a MySQL test container
2. Run database migrations
3. Execute all unit and integration tests
4. Shut everything down and remove test volumes (the second command)

## Performance & Load Testing

The system was load tested using k6 to simulate concurrent users performing read operations and generating analytics reports.

- Handles ~60 concurrent users comfortably
- Scales up to ~80 concurrent users before performance degradation
- Bottleneck identified in analytics/reporting pipeline due to heavy database usage and transaction scope contention
- Maximum throughput observed: ~60 requests/sec

See `/docs/05-performance/load-testing.md` for full results and analysis.

---

## Tech Stack

| Category        | Technology |
|-----------------|-----------|
| Backend         | .NET 10 |
| Database        | MySQL |
| Background Jobs | Hangfire |
| Job Storage     | Redis |
| Logging         | Serilog + ELK |
| Metrics         | Prometheus |
| Dashboards      | Grafana |
| Tracing         | OpenTelemetry + Jaeger |
| Containers      | Docker |
| Testing         | NUnit |
| Data Generation | Bogus |
| Load Testing    | k6 |

---

## Documentation

Detailed documentation is available in the `/docs` folder:

| Document                 | Description |
|--------------------------|------------|
| docs/02-architecture/architecture-overview.md | System architecture and design decisions |
| docs/02-architecture/cqrs-dispatcher.md | CQRS and dispatcher implementation |
| docs/02-architecture/background-jobs.md | Background job system |
| docs/04-observability/observability.md | Logging, metrics, tracing |
| docs/03-data-model/database.md | Database schema and analytics tables |
| docs/01-getting-started/development-setup.md | Development environment setup |
