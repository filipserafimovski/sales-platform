# Runtime Configuration

SalesPlatform runtime configuration is supplied through environment variables and Compose env files. Checked-in files are examples; real deployment secrets should remain outside source control.

## Configuration Sources

Primary sources:

- `infrastructure/env/.env.example`
- `infrastructure/env/.env.hetzner.example`
- `infrastructure/compose/docker-compose.yml`
- `infrastructure/compose/docker-compose.hetzner.yml`
- `.gitlab-ci.yml`

The local full stack uses `.env`. The public VPS stack uses `.env.hetzner`.

## Core Variables

| Variable | Used By | Purpose |
| --- | --- | --- |
| `SALESPLATFORM_DEFAULT_CONNECTION` | API, worker, orchestrator, tools | Main MySQL connection string |
| `SALESPLATFORM_JWT_KEY` | API | JWT signing key |
| `SALESPLATFORM_REDIS` | API, worker, orchestrator | Redis connection string |
| `SALESPLATFORM_REPORTS_PATH` | API, worker | Report file storage path |
| `SALESPLATFORM_CORS_ALLOWED_ORIGINS` | API | Allowed frontend origins |
| `VITE_API_URL` | UI | Browser API base URL |
| `VITE_TURNSTILE_SITE_KEY` | UI | Public Turnstile site key |

## Public Deployment Variables

The Hetzner Compose file injects production runtime values into:

- MySQL.
- Redis.
- API.
- UI.
- Worker.
- Orchestrator.
- Migrator.
- Seeder.

See:

- `infrastructure/compose/docker-compose.hetzner.yml`
- `infrastructure/env/.env.hetzner.example`

Important public-demo settings:

- `VITE_API_URL=/api` so the browser calls the Nginx API route.
- Redis includes a password.
- API and UI bind to host loopback and are fronted by Nginx.
- Reviewer provisioning variables are required for public reviewer sessions.

## Reviewer Provisioning

Reviewer provisioning uses:

- `SALESPLATFORM_REVIEWER_ADMIN_CONNECTION`
- `SALESPLATFORM_REVIEWER_DATABASE_PREFIX`
- `SALESPLATFORM_REVIEWER_TTL_MINUTES`
- `SALESPLATFORM_REVIEWER_PASSWORD_BYTES`
- `SALESPLATFORM_REVIEWER_CLEANUP_BATCH_SIZE`
- `SALESPLATFORM_REVIEWER_BROWSER_SESSION_COOKIE`
- `SALESPLATFORM_TURNSTILE_SECRET_KEY`

Configuration is read by:

- `SalesPlatform/src/SalesPlatform.Infrastructure/ReviewerProvisioning/Configuration/ReviewerEnvironmentOptions.cs`

If the reviewer admin connection is absent, reviewer provisioning is disabled by startup initialization rather than partially configured.

## Business Policy

Discount and commission behavior is configurable:

- `SALESPLATFORM_DISCOUNT_SINGLE_ITEM_MAX_PERCENT`
- `SALESPLATFORM_DISCOUNT_TWO_ITEM_MAX_PERCENT`
- `SALESPLATFORM_DISCOUNT_THREE_PLUS_ITEM_MAX_PERCENT`
- `SALESPLATFORM_COMMISSION_*`

Configuration is read by:

- `SalesPlatform/src/SalesPlatform.Application/Common/BusinessPolicyOptions.cs`

## Reports and Email

Report configuration:

- `SALESPLATFORM_ACTIVITY_REPORT_MAX_DAYS`
- `SALESPLATFORM_ACTIVITY_REPORT_MAX_ACTIVE_REQUESTS_PER_USER`
- `SALESPLATFORM_REPORT_RETENTION_DAYS`
- `SALESPLATFORM_REPORTS_PATH`

Email configuration:

- `SALESPLATFORM_LEAD_EMAILS_ENABLED`
- `SALESPLATFORM_SMTP_HOST`
- `SALESPLATFORM_SMTP_PORT`
- `SALESPLATFORM_SMTP_ENABLE_SSL`
- `SALESPLATFORM_SMTP_FROM`
- `SALESPLATFORM_SMTP_USERNAME`
- `SALESPLATFORM_SMTP_PASSWORD`

Lead emails are disabled by default for local/demo environments.

## Observability

The full local stack can provide Prometheus, Grafana, Jaeger, Logstash, Elasticsearch, and Kibana.

Runtime variables:

- `PROMETHEUS_PORT`
- `JAEGER_HOST`
- `JAEGER_PORT`
- `LOGSTASH_HOST`

The public Hetzner stack is intentionally stripped down and primarily uses container health checks and Docker logs unless observability services are deployed separately.

## CI Variables

CI defines test database connection strings in `.gitlab-ci.yml`:

- `SALESPLATFORM_DEFAULT_CONNECTION`
- `SALESPLATFORM_TEST_DB_CONNECTION`

The integration test stage runs migrations against the test database before tests execute.

## Secret Handling

Do not commit real values for:

- MySQL passwords.
- Redis password.
- JWT key.
- SMTP password.
- Turnstile secret.
- Reviewer admin connection string.
- Seed account passwords for a public deployment.

The example env files document required shape, not production values.

