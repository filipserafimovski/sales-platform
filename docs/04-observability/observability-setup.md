# Observability Setup (Grafana, Prometheus, Jaeger, ELK)

This project includes an observability stack for monitoring, tracing, and logging:

- Prometheus → Metrics collection
- Grafana → Dashboards & visualization
- Jaeger → Distributed tracing
- Elasticsearch + Kibana → Logging

This document explains how to set up Grafana dashboards for monitoring system performance.

---

# 1. Access Grafana

After running:
```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up
```

Open Grafana:
```
http://localhost:3000
```

Default credentials:
```
Username: admin
Password: admin
```

---

# 2. Add Prometheus Data Source

In Grafana:

1. Go to **Connections → Data Sources**
2. Click **Add data source**
3. Select **Prometheus**
4. URL: ```http://prometheus:9090```
5. Click **Save & Test**

---

# 3. API Dashboard

Create a new dashboard → Add panels.

## Panel 1 — Request Rate (RPS)

**Query:**
```
sum(rate(http_server_request_duration_seconds_count[1m]))
```

**Unit:** requests/sec  
**Title:** API Request Rate

---

## Panel 2 — Average Response Time

**Query:**
```
sum(rate(http_server_request_duration_seconds_sum[1m]))
/
sum(rate(http_server_request_duration_seconds_count[1m]))
```

**Unit:** seconds  
**Title:** Avg Response Time

---

## Panel 3 — P95 Response Time

**Query:**
```
histogram_quantile(0.95,
  sum(rate(http_server_request_duration_seconds_bucket[1m])) by (le)
)
```

**Unit:** seconds  
**Title:** P95 Response Time

---

## Panel 4 — Error Rate

**Query:**
```
sum(rate(http_server_request_duration_seconds_count{http_response_status_code=~"5.."}[1m]))
/
sum(rate(http_server_request_duration_seconds_count[1m]))
```

**Unit:** percent (0–1)  
**Title:** Error Rate

---

## Panel 5 — Requests by Endpoint

**Query:**
```
sum(rate(http_server_request_duration_seconds_count[1m])) by (http_route)
```

**Visualization:** Bar chart  
**Title:** Requests per Endpoint

---

# 4. MySQL Dashboard

## Panel 1 — MySQL Connections

**Query:**
```
mysql_global_status_threads_connected
```

**Title:** MySQL Connections

---

## Panel 2 — Queries Per Second

**Query:**
```
rate(mysql_global_status_queries[1m])
```

**Title:** MySQL Queries/sec

---

## Panel 3 — Slow Queries

**Query:**
```
rate(mysql_global_status_slow_queries[1m])
```

**Title:** Slow Queries/sec

---

## Panel 4 — InnoDB Row Locks

**Query:**
```
mysql_global_status_innodb_row_lock_waits
```

**Title:** InnoDB Row Lock Waits

---

# 5. Hangfire / Worker Dashboard

## Panel 1 — Jobs Processed Per Second

**Query:**
```
rate(hangfire_succeeded_jobs_total[1m])
```

**Title:** Jobs/sec

---

## Panel 2 — Failed Jobs

**Query:**
```
rate(hangfire_failed_jobs_total[1m])
```

**Title:** Failed Jobs/sec

---

## Panel 3 — Queue Length

**Query:**
```
hangfire_enqueued_jobs
```

**Title:** Hangfire Queue Length

---

# 6. Redis Dashboard

## Panel 1 — Redis Connected Clients

**Query:**
```
redis_connected_clients
```

**Title:** Redis Connected Clients

---

## Panel 2 — Redis Memory Usage

**Query:**
```
redis_memory_used_bytes
```

**Title:** Redis Memory Usage

---

## Panel 3 — Redis Commands/sec

**Query:**
```
rate(redis_commands_processed_total[1m])
```

**Title:** Redis Commands/sec

---

# 7. What To Watch During Load Testing

When running load tests, monitor:

| Component | Metric | What It Means |
|----------|-------|---------------|
| API | P95 latency | User experience |
| API | RPS | Traffic |
| MySQL | Connections | DB saturation |
| MySQL | Slow queries | Query performance |
| Hangfire | Queue length | Worker bottleneck |
| Redis | Memory | Job queue pressure |

If:
- MySQL connections max out → DB bottleneck
- Hangfire queue grows → Worker bottleneck
- P95 increases → System under stress
- Error rate increases → System overloaded

---

# 8. Tracing (Jaeger)

Open Jaeger:
```
http://localhost:16686
```


Use it to trace slow requests:
- Login
- Get Leads
- Generate Activity Report

Look for:
- Slow DB queries
- Slow handlers
- External calls

The local compose stack sends traces to Jaeger through OTLP gRPC at:
```
OTEL_EXPORTER_OTLP_ENDPOINT=http://jaeger:4317
```

---

# 9. Logging (Elasticsearch + Kibana)

The system uses Elasticsearch for centralized log storage and Kibana for log visualization and search.

Logs are collected from all services (API, Worker, etc.) and stored in Elasticsearch using index pattern:
```
salesplatform-logs-*
```

Each day, a new index is created automatically:

| Index Name | Contains |
|-------------|---------|
| salesplatform-logs-2026.03.20 | Logs for March 20 |
| salesplatform-logs-2026.03.21 | Logs for March 21 |
| salesplatform-logs-2026.03.22 | Logs for March 22 |

This is called a **time-based index pattern** and is commonly used in production systems to manage large volumes of logs.

---

## Access Kibana

Open Kibana:
```
http://localhost:5601
```


### Create Index Pattern

1. Go to **Stack Management → Index Patterns**
2. Click **Create index pattern**
3. Enter:
```
salesplatform-logs-*
```

4. Select `@timestamp` as the time field
5. Click **Create**

You can now search and filter logs in **Discover**.

To add a field:
1. Locate it in the left sidebar
2. Click the **"+" (Add)** button next to the field name

### Why This Matters

This column setup gives you a clean, production-grade log view:

- **EnvironmentName** → Distinguish environments (dev, staging, prod)
- **Level** → Quickly identify errors and warnings
- **message** → Main log content
- **TraceId** → Correlate logs with Jaeger traces
- **SpanId** → Identify the specific span active when the log was emitted
- **ThreadId** → Useful for debugging concurrency issues
- **ElapsedMilliseconds** → Spot slow requests instantly
- **RequestPath** → Identify which endpoint generated the log

This layout allows you to scan logs efficiently during load tests and incidents without opening each individual entry.

### Verify Your Setup

To confirm everything is configured correctly, compare your Kibana view with:
``
/docs/04-observability/screenshots/logs/Kibana Setup.png
``

Your table should closely match the structure shown in that screenshot.

---

## Useful Log Searches

### Errors Only
```
level: "Error"
```

### Logs From API Only
```
service: "salesplatform-api"
```

### Logs From Worker Only
```
service: "salesplatform-worker"
```

### Slow Requests
```
message: "Slow request"
```


---

## Retention Policy (Important)

To prevent Elasticsearch from filling up disk space, an index retention policy is configured.

Old log indices are automatically deleted after a fixed number of days.

Example retention policy:

| Index Age | Action |
|-----------|-------|
| 0–7 days | Keep |
| > 7 days | Delete |

This ensures logs do not consume unlimited disk space in Docker volumes.

Retention is implemented using Elasticsearch Index Lifecycle Management (ILM) or a scheduled cleanup job.

This is important in real systems because log storage can grow very quickly under load.

---

## Cross-Tool Correlation (The Debugging Flow)

The `TraceId` value connects a static log entry in Kibana to a visual timeline in Jaeger.

1. Start the full local stack from the repo root:
```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up --build -d
```

2. Confirm the app and observability services are healthy enough to verify:
```
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml ps
```

3. Generate a request that emits both a trace and an application log:
```
curl -s -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@sales-platform.test","password":"Admin123!"}'
```

4. Open Kibana at `http://localhost:5601`, go to **Discover**, and use the `salesplatform-logs-*` data view.

5. Search for the login log:
```
message: "Login attempt"
```

6. Expand the log row and copy `TraceId`.

7. Open Jaeger at `http://localhost:16686`, paste that value into **Search by Trace ID**, and open the trace.

8. Confirm the trace contains the API request span and related application/database spans for the same login request.

> **Pro Tip:** Use this same flow for "Slow Request" warnings. `TraceId` will show you exactly where the milliseconds were spent (e.g., a missing index in MySQL or a slow Redis response).

---

## What To Look For In Logs During Load Tests

When running load tests, check Kibana for:

| Symptom | What It Means |
|--------|---------------|
| Many 500 errors | Application issue |
| Timeout errors | DB or Redis bottleneck |
| Deadlock errors | DB contention |
| "Slow request" warnings | Performance bottleneck |
| Worker job failures | Background processing issue |

Logs should be correlated with:
- Grafana metrics
- Jaeger traces

This provides the local observability stack:
- Metrics → Prometheus/Grafana
- Logs → Elasticsearch/Kibana
- Traces → Jaeger

This combination is a standard observability setup for distributed systems.

---

# Summary

This observability stack allows you to monitor:

- API performance
- Database performance
- Background job processing
- Cache usage
- Distributed traces
- Logs

Together with load testing, this gives practical visibility into system behavior under load without claiming production-grade telemetry completeness.
