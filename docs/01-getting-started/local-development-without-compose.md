# Local Development Without Compose

This guide documents how the repository keeps normal local development separate from the containerized demo and deployment environments.

The goal is a fast local workflow: run MySQL and Redis on `localhost`, run the migrator and seeder once, start the backend services from the IDE or `dotnet run`, and start the UI with `npm run dev`.

The Docker Compose stacks remain available for full-stack development, isolated tests, and the public demo deployment, but they are not required for everyday local app work.

---

## 1. Local Development Shape

The normal local workflow is:

1. Start local MySQL 8.
2. Start local Redis.
3. Set local environment variables.
4. Run the database migrator once.
5. Run the data seeder once.
6. Start API, Worker, and Orchestrator locally.
7. Start the UI with Vite.

```bash
dotnet run --project SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj
dotnet run --project SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/SalesPlatform.Tools.DataSeeder.csproj
dotnet run --project SalesPlatform/src/SalesPlatform.API/SalesPlatform.API.csproj
dotnet run --project SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj
dotnet run --project SalesPlatform/src/SalesPlatform.Orchestrator/SalesPlatform.Orchestrator.csproj
```

```bash
cd SalesPlatform/ui
npm run dev
```

This starts the browser UI on `http://localhost:5173` and the API on `http://localhost:5000`.

---

## 2. Required Local Services

Local development expects only these external services:

| Service | Local default | Purpose |
|---------|---------------|---------|
| MySQL 8 | From `SALESPLATFORM_DEFAULT_CONNECTION` | Main application database |
| Redis | `localhost:6379` | Hangfire storage, cache, locks |

The local flow does not require:

- `docker-compose.yml`
- the public-demo Hetzner stack
- the observability stack
- containerized API, Worker, Orchestrator, or UI services

The app still uses the same production-shaped infrastructure abstractions locally. The difference is only where the backing services run.

---

## 3. Environment Variables

At minimum, local backend execution needs:

```env
ASPNETCORE_ENVIRONMENT=Development
SALESPLATFORM_DEFAULT_CONNECTION=Server=localhost;Port=3306;User ID=...;Password=...;Database=sales_platform
SALESPLATFORM_JWT_KEY=...
SALESPLATFORM_REDIS=localhost:6379
SALESPLATFORM_REPORTS_PATH=./reports
```

Optional fixed seed credentials can be set with:

```env
SALESPLATFORM_SEED_ADMIN_EMAIL=admin@sales-platform.test
SALESPLATFORM_SEED_ADMIN_PASSWORD=Admin123!
SALESPLATFORM_SEED_MANAGER_EMAIL=manager@sales-platform.test
SALESPLATFORM_SEED_MANAGER_PASSWORD=Admin123!
SALESPLATFORM_SEED_SALESREP_EMAIL=salesrep@sales-platform.test
SALESPLATFORM_SEED_SALESREP_PASSWORD=Admin123!
```

The local environment can use the same `.env` values as Compose, but the important point is that the running process receives the variables. Docker is not the owner of local configuration.

---

## 4. One-Shot Database Bootstrap

The local database is prepared by the same tools that Compose uses:

- `SalesPlatform.Tools.DatabaseMigrator`
- `SalesPlatform.Tools.DataSeeder`

The migrator resolves its target connection in this order:

1. `--connection`
2. `SALESPLATFORM_MIGRATOR_TARGET_CONNECTION`
3. `SALESPLATFORM_DEFAULT_CONNECTION`
4. `SALESPLATFORM_TEST_DB_CONNECTION`

Code anchor:

- [`SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/Program.cs`](../../SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/Program.cs)

The seeder reads `SALESPLATFORM_DEFAULT_CONNECTION`, inserts the demo dataset once, and exits early when the database is already seeded.

Code anchor:

- [`SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/Program.cs`](../../SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/Program.cs)

This keeps local setup simple: create the database, run migrator, run seeder, then start services. There is no long-running migrator or seeder process in the local workflow.

---

## 5. Backend Local-First Anchors

The backend has development-specific behavior where it helps the local workflow, while keeping runtime service wiring the same.

### API Development Mode

`SalesPlatform.API` enables Swagger only in development:

```csharp
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

Code anchor:

- [`SalesPlatform/src/SalesPlatform.API/Program.cs`](../../SalesPlatform/src/SalesPlatform.API/Program.cs)

The API launch profile binds to `http://localhost:5000` and sets `ASPNETCORE_ENVIRONMENT=Development`.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.API/Properties/launchSettings.json`](../../SalesPlatform/src/SalesPlatform.API/Properties/launchSettings.json)

### Local CORS Defaults

The API allows the Vite development origin by default:

```csharp
"http://localhost:5173",
"http://127.0.0.1:5173"
```

That means the local UI can call the local API without running Nginx or the containerized UI server.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.API/Program.cs`](../../SalesPlatform/src/SalesPlatform.API/Program.cs)

### Local Logging

Development logs use readable console output, while non-development environments use JSON formatting.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.Infrastructure/Logging/LoggingSetup.cs`](../../SalesPlatform/src/SalesPlatform.Infrastructure/Logging/LoggingSetup.cs)

### Database Connection

Application data access reads `SALESPLATFORM_DEFAULT_CONNECTION` through `DbConnectionFactory`.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.Infrastructure/Data/DbConnectionFactory.cs`](../../SalesPlatform/src/SalesPlatform.Infrastructure/Data/DbConnectionFactory.cs)

### Redis Connection

Redis defaults to `localhost:6379` when `SALESPLATFORM_REDIS` is not set.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.Infrastructure/Redis/RedisConnectionFactory.cs`](../../SalesPlatform/src/SalesPlatform.Infrastructure/Redis/RedisConnectionFactory.cs)

### Shared Runtime Wiring

API, Worker, and Orchestrator use the same infrastructure registrations for local and containerized execution. Redis cache, locks, Hangfire storage, repositories, unit of work, reviewer provisioning services, and tenant-aware key formatting are registered in one place.

Code anchor:

- [`SalesPlatform/src/SalesPlatform.Infrastructure/DependencyInjection.cs`](../../SalesPlatform/src/SalesPlatform.Infrastructure/DependencyInjection.cs)

---

## 6. UI Local-First Anchors

The UI local path is intentionally simple:

```bash
cd SalesPlatform/ui
npm run dev
```

The Vite dev server runs on port `5173`.

Code anchor:

- [`SalesPlatform/ui/package.json`](../../SalesPlatform/ui/package.json)

In local Vite development, the API client falls back to `http://localhost:5000/api` when no runtime app config is provided.

Code anchor:

- [`SalesPlatform/ui/src/lib/api.js`](../../SalesPlatform/ui/src/lib/api.js)

In the containerized UI server, `/app-config.js` is generated from runtime environment variables and defaults to `/api`, which is correct behind the public-demo reverse proxy.

Code anchor:

- [`SalesPlatform/ui/server.js`](../../SalesPlatform/ui/server.js)

This is the key separation:

- Local Vite UI talks directly to `http://localhost:5000/api`.
- Containerized UI uses `/api` so Nginx can route browser traffic to the API service.

---

## 7. How Compose Fits In

Compose is still useful, but it serves different workflows:

| Compose file | Purpose |
|--------------|---------|
| `infrastructure/compose/docker-compose.yml` | Full local stack, including observability |
| `infrastructure/compose/docker-compose.test.yml` | Isolated containerized test execution |
| `infrastructure/compose/docker-compose.hetzner.yml` | Single-VPS public demo deployment |

The local no-compose workflow is intentionally smaller. It keeps the feedback loop fast and avoids starting observability, reverse proxy, containerized UI, and containerized app services when all you need is backend + UI development.

---

## 8. Why This Is Easy To Reuse

For future projects, the reusable pattern is:

- Keep local app services runnable with normal framework tooling.
- Keep database bootstrap as explicit one-shot tools.
- Make local browser origins first-class CORS defaults.
- Let development mode enable only local conveniences such as Swagger and readable logs.
- Keep production/container URL assumptions out of local Vite development.
- Make container runtime config explicit through environment-backed generated config.
- Keep local and containerized execution on the same application abstractions.

This avoids two common failure modes:

- local development only working when the full Compose stack is running
- container deployment requiring code changes because local URLs were hardcoded into runtime behavior

The result is a repo that can run locally with MySQL, Redis, `dotnet run`, and `npm run dev`, while still supporting full containerized demo and deployment flows.
