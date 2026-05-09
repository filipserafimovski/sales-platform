# Observability

Sales Platform implements a **full telemetry stack** to monitor system behavior, performance, and health.

**Diagram Reference:** right-hand side of [`../diagrams/system-architecture.png`](../diagrams/system-architecture.png)

---

## 1. Observability Pillars

| Pillar  | Tool |
|--------|------|
| Logs   | Elasticsearch + Kibana (structured logs via Serilog → Logstash → Elasticsearch → Kibana) |
| Metrics| Prometheus → Grafana |
| Traces | OpenTelemetry → Jaeger |

This telemetry stack covers **API, Worker, and Orchestrator services**, including all background jobs. I also collect ASP.NET Core, and MySqlConnector emitted telemetry data.

---

## 2. Logging

### Structured Logging

- All services use **Serilog** for structured JSON logs  
- Logs include:
  - Timestamp  
  - Log level  
  - Correlation ID  
  - User context (`SystemCurrentUser` for background jobs)  
- Logs are enriched and sent through **Logstash** to **Elasticsearch** for storage and visualization in **Kibana**

### Request and Job Logging

- **API requests:** Controllers log incoming requests, responses, and duration  
- **Background jobs:** Each job logs start, completion, duration, and errors  
- Correlation IDs propagate across API → Worker → MySQL → jobs, enabling full traceability


---

## 3. Metrics

- Applications expose `/metrics` endpoints scraped by **Prometheus**  
- Collected metrics include:
  - HTTP request counts and durations  
  - Background job durations, success/failure counts  
  - Queue lengths and processing times  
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
- Correlation IDs ensure request context is preserved across services


---

## 5. Observability for Background Jobs

- Background jobs execute commands/queries via the dispatcher  
- Jobs run under `SystemCurrentUser` context  
- All metrics, logs, and traces are generated consistently with API requests  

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

Sales Platform’s observability stack ensures:

- **Logs:** Structured, centralized, searchable, and traceable across all services  
- **Metrics:** Real-time operational monitoring and dashboards  
- **Traces:** End-to-end visibility across API, Worker, Orchestrator, and database  
- **Consistency:** Background jobs produce the same telemetry as API requests  
- **Actionability:** Metrics, logs, and traces together enable rapid detection of issues, bottlenecks, and performance anomalies
