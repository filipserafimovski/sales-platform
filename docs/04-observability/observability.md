# Observability

Sales Platform includes a local telemetry stack to monitor system behavior, performance, and health during development and demo verification.

**Diagram Reference:** right-hand side of [`../diagrams/system-architecture.png`](../diagrams/system-architecture.png)

---

## 1. Observability Pillars

| Pillar  | Tool |
|--------|------|
| Logs   | Elasticsearch + Kibana (structured logs via Serilog → Logstash → Elasticsearch → Kibana) |
| Metrics| Prometheus → Grafana |
| Traces | OpenTelemetry → Jaeger |

This telemetry stack covers **API, Worker, and Orchestrator services**. It collects ASP.NET Core, HTTP client, runtime, MySqlConnector, and application dispatcher telemetry where those instrumentations emit data.

---

## 2. Logging

### Structured Logging

- All services use **Serilog** for structured logs  
- Logs include:
  - Timestamp  
  - Log level  
  - Service name  
  - Environment  
  - Thread ID  
- Logs are enriched and sent through **Logstash** to **Elasticsearch** for storage and visualization in **Kibana**

### Request and Job Logging

- **API requests:** ASP.NET Core instrumentation emits request telemetry; application logs capture handler and domain events where implemented  
- **Background jobs:** Jobs using `JobExecutor` emit success/failure metrics and structured logs around execution  
- Logs emitted inside an active request or job activity include `TraceId` and `SpanId` properties so Kibana logs can be correlated with Jaeger traces


---

## 3. Metrics

- Applications expose `/metrics` endpoints scraped by **Prometheus**  
- Collected metrics include:
  - HTTP request counts and durations  
  - Runtime metrics  
  - Custom background job enqueue/success/failure counters  
  - MySQL and Redis exporter metrics in the local compose stack  
- Dashboards in **Grafana** visualize key metrics for operational monitoring


---

## 4. Distributed Tracing

- **OpenTelemetry** collects distributed traces from API, Worker, and Orchestrator  
- Visualized in **Jaeger**  
- Traces cover:
  - HTTP requests  
  - Commands/queries routed via dispatcher  
  - Background jobs  
  - Database operations in MySQL  
- Trace export uses the OpenTelemetry Protocol endpoint configured by `OTEL_EXPORTER_OTLP_ENDPOINT`
- Trace context is provided by OpenTelemetry instrumentation. Logs are enriched from the active `Activity` with `TraceId` and `SpanId`.


---

## 5. Observability for Background Jobs

- Background jobs execute commands/queries via the dispatcher  
- Jobs run under `SystemCurrentUser` context  
- Jobs that use the shared execution helper emit the common job metrics and traces. Reviewer provisioning jobs are demo control-plane infrastructure and do not follow every application-job convention.  

---

## 6. Accessing Telemetry Tools

After running the app:

```bash
docker compose --env-file .env -f infrastructure/compose/docker-compose.yml up
```

Access the tools at:

| Tool        | URL |
|------------|-----|
| Grafana    | http://localhost:3000 |
| Kibana     | http://localhost:5601 |
| Jaeger     | http://localhost:16686 |
| Prometheus | http://localhost:9090 |

---

## Summary

Sales Platform’s observability stack provides:

- **Logs:** Structured, centralized, and searchable across all services  
- **Metrics:** Real-time operational monitoring and dashboards  
- **Traces:** Visibility across API, Worker, Orchestrator, and database instrumentation  
- **Consistency:** Shared telemetry wiring across the main services, with documented exceptions for reviewer-demo jobs  
- **Actionability:** Metrics, logs, and traces together enable rapid detection of issues, bottlenecks, and performance anomalies
