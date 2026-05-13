# Development Setup

This guide explains how to set up the Sales Platform for local development using Docker, run migrations and seeders, and how to manage the database.

---

## 1. Environment Variables (`.env`)

The application relies on environment variables defined in a `.env` file at the repository root. To set up locally:

1. Copy the example file:

```
cp infrastructure/env/.env.example .env
```

2. Edit `.env` and set your values:

- **MySQL**
  - `SALESPLATFORM_MYSQL_ROOT_PASSWORD` – root password
  - `SALESPLATFORM_MYSQL_DATABASE` – default database name
- **App**
  - `SALESPLATFORM_DEFAULT_CONNECTION` – main connection string
  - `SALESPLATFORM_JWT_KEY` – JWT signing key
  - `SALESPLATFORM_REDIS` – Redis connection string
  - `SALESPLATFORM_REPORTS_PATH` – reports folder
  - `SALESPLATFORM_CORS_ALLOWED_ORIGINS` – comma-separated browser origins allowed by the API
  - `SALESPLATFORM_SEED_ADMIN_EMAIL` – optional local seeded admin email
  - `SALESPLATFORM_SEED_ADMIN_PASSWORD` – optional local seeded admin password
  - `SALESPLATFORM_SEED_MANAGER_NAME` / `EMAIL` / `PASSWORD` – optional fixed demo manager identity
  - `SALESPLATFORM_SEED_SALESREP_NAME` / `EMAIL` / `PASSWORD` – optional fixed demo sales rep identity

Optional runtime knobs are documented where they matter:

- Public reviewer provisioning variables live in `infrastructure/env/.env.hetzner.example`.
- Rate-limit and report-retention variables are required by the Hetzner public-demo stack and have application defaults for local development.
- `SALESPLATFORM_ENABLE_HANGFIRE_DASHBOARD` can expose `/hangfire`; leave it unset or `false` unless you explicitly need the dashboard.
- `SALESPLATFORM_DEFAULT_PHONE_REGION` controls the default phone normalization region and defaults to `MK`.
- `SALESPLATFORM_MIGRATOR_TARGET_CONNECTION` is an optional direct migrator override; Docker compose normally uses `SALESPLATFORM_DEFAULT_CONNECTION`.

`.env` is automatically used by `docker compose` to inject environment variables into containers.

---

## 2. Compose Files

This repository uses different Docker Compose files for different purposes:

- `infrastructure/compose/docker-compose.yml` – local full-stack development
- `infrastructure/compose/docker-compose.test.yml` – isolated test execution
- `infrastructure/compose/docker-compose.hetzner.yml` – single-VPS public demo deployment

---

## 3. Docker Compose

Run the platform with:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up
```

This starts all services:

- **mysql** – database
- **redis** – caching and job queue
- **migrator** – applies database migrations
- **seeder** – seeds demo data
- **api** – backend API
- **worker** – background jobs
- **orchestrator** – recurring jobs scheduler
- **prometheus/grafana/jaeger/logstash/kibana/elasticsearch** – observability stack

### Volumes

Persistent storage is configured for:

- `mysql_data` – MySQL data
- `reports_data` – generated reports
- `grafana_data` – Grafana dashboards
- `prometheus_data` – Prometheus metrics
- `elasticsearch_data` – Elasticsearch indices

---

## 4. Database Migrator

The **migrator service** applies schema changes to the database:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml run --rm migrator
```

- Runs all migrations from `SalesPlatform.Tools.DatabaseMigrator`
- Ensures the database is up-to-date before seeding or starting services

---

## 5. Data Seeder

The **seeder service** populates the database with demo data:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml run --rm seeder
```

- Depends on successful completion of migrations
- Populates employees, companies, products, leads, and other operational data

---

## 6. Wiping the Database

To reset the database:

1. Stop all containers:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml down
```

2. Remove volumes:

```
docker volume rm salesplatform_mysql_data
```

3. Recreate containers:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up --build
```

This ensures a clean database and fresh demo data.

---

## 7. Running Locally vs Docker

### Local

- Requires installed **.NET SDK**, **MySQL 8**, and **Redis**
- Run migrations:

```bash
dotnet run --project SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj
```

- Run seeder:

```bash
dotnet run --project SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/SalesPlatform.Tools.DataSeeder.csproj
```

- **Important:** To run `api`, `worker`, or `orchestrator` locally, you must at least have Redis running. Start it with:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up redis
```

- Then run services:

```bash
dotnet run --project SalesPlatform/src/SalesPlatform.API/SalesPlatform.API.csproj
dotnet run --project SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj
dotnet run --project SalesPlatform/src/SalesPlatform.Orchestrator/SalesPlatform.Orchestrator.csproj
```

### Docker

- Fully containerized, no local DB required
- Single command:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up
```

- Optional: rebuild containers:

```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up --build
```

### Public Demo / Hetzner

For a stripped-down public-demo deployment, use the dedicated stack:

```bash
cp infrastructure/env/.env.hetzner.example .env.hetzner
docker compose --env-file .env.hetzner -f infrastructure/compose/docker-compose.hetzner.yml up --build -d
```

For the real VPS deployment, set `VITE_API_URL=/api` in `.env.hetzner` so the browser reaches the API through Nginx instead of trying to call `localhost`.

That deployment is designed for:

- `mysql`
- `migrator`
- `seeder`
- `redis`
- `api`
- `ui`
- `worker`
- `orchestrator`

Reviewer session provisioning on the VPS also requires:

```env
SALESPLATFORM_REVIEWER_ADMIN_CONNECTION=Server=mysql;Port=3306;User ID=root;Password=...;Database=mysql
SALESPLATFORM_TURNSTILE_SECRET_KEY=...
VITE_TURNSTILE_SITE_KEY=...
SALESPLATFORM_REVIEWER_PROVISIONING_RATE_LIMIT_PER_MINUTE=5
```

The base seeded accounts still exist in the default `sales_platform` database, but the public reviewer flow provisions a fresh isolated database per reviewer session. Reviewers use the public landing page, pass Turnstile, wait for the session to become ready, and then sign in with the generated credentials shown in the UI.

Reviewer provisioning is demo-only infrastructure for short-lived portfolio review sessions. It should not be treated as a production customer onboarding or long-term credential-management design.

### Tests (Containerized)

For clones or contributors, use `infrastructure/compose/docker-compose.test.yml`:

```
docker compose -f infrastructure/compose/docker-compose.test.yml up --build
```

- Starts MySQL test instance and migrator
- Runs all Application, Domain, Infrastructure, and Integration tests
- Ensures isolated environment without affecting main database

---

## Summary

- Copy `infrastructure/env/.env.example` to `.env` and set your variables
- `.env` holds all sensitive and configurable variables
- `docker compose` orchestrates services and persistence
- Migrator ensures schema consistency
- Seeder provides demo data for development
- Wiping DB uses `docker volume rm` for a clean start
- Local setup is optional but mirrors Docker behavior for development
- Redis must be running to run API, worker, or orchestrator locally
- Containerized tests ensure safe and reproducible environment
