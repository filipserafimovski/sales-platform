# Load Testing

Load testing was performed using k6 to simulate concurrent users interacting with the system.

## Test Scenario

The following user behavior was simulated:

| Scenario | Concurrent Users | Action |
|---------|------------------|--------|
| Leads Read | 20 | GET /api/leads/by-salesrep/{id} |
| No Call List | 10 | GET /api/nocalllist |
| Activity Report | 10 | POST /api/analytics/activity-report/{id} |
| **Total** | **40** | Mixed workload |

Test duration: 2 minutes.

---

## How to Run the Load Test

1. Navigate to the project root directory:

```
cd /path/to/your/project
```

2. Run the load test script with custom virtual users (VUs):

```
./scripts/run-load-test.sh <LEADS_VUS> <NOCALL_VUS> <REPORT_VUS>
```

### Example

```
./scripts/run-load-test.sh 40 20 20
```

This will start:
- 40 VUs hitting `/api/leads/by-salesrep/1`
- 20 VUs hitting `/api/nocalllist`
- 20 VUs hitting `/api/analytics/activity-report`

### Defaults

If no parameters are provided:

```
./scripts/run-load-test.sh
```

Defaults will be used:
- LEADS_VUS = 20  
- NOCALL_VUS = 10  
- REPORT_VUS = 10  

---

## Results (Baseline Test - 40 VUs)

| Metric | Value |
|-------|------|
| Average Response Time | 152 ms |
| Median Response Time | 5.7 ms |
| P90 Response Time | 508 ms |
| P95 Response Time | 841 ms |
| Max Response Time | 2.53 s |
| Error Rate | 0% |
| Requests per Second | ~30 |

---

## Results (Extended Test - 80 VUs)

| Metric | Value |
|-------|------|
| Average Response Time | 181 ms |
| Median Response Time | 33 ms |
| P90 Response Time | 187 ms |
| P95 Response Time | 293 ms |
| Max Response Time | 7.37 s |
| Error Rate | 0.27% |
| Requests per Second | ~59 |

### Endpoint Breakdown

- **GET /api/leads/by-salesrep**
  - 100% success rate
  - Stable under load

- **GET /api/nocalllist**
  - 100% success rate
  - Consistent performance

- **POST /api/analytics/activity-report**
  - 98% success rate
  - 20 failed requests observed
  - Primary source of latency spikes

  ---

## Results (Stress Test - 120 VUs)

| Metric | Value |
|-------|------|
| Average Response Time | 869 ms |
| Median Response Time | 344 ms |
| P90 Response Time | 2.07 s |
| P95 Response Time | 4.48 s |
| Max Response Time | 9.56 s |
| Error Rate | 0.21% |
| Requests per Second | ~57 |

### Observations

- Throughput plateaued at ~57 req/s, indicating a system bottleneck.
- Tail latency increased significantly (p95 > 4s).
- Errors appeared on the activity report endpoint.
- Read endpoints remained stable, but overall response time increased due to system resource contention.

---

## Observations

- Read endpoints were consistently fast and stable under both 40 and 80 VUs.
- Median response times remain low, indicating most requests are processed quickly.
- Tail latency (p95 and max) increases significantly under higher load.
- The activity report endpoint introduces:
  - Occasional failures under load
  - High latency spikes (up to 7+ seconds)
- Increased throughput (~59 req/s) did not destabilize the system overall.

---

## Capacity Analysis

| Concurrent Users | Avg Latency | P95 Latency | Errors | Throughput |
|------------------|------------|-------------|--------|------------|
| 40 | 152 ms | 841 ms | 0% | 30 req/s |
| 80 | 181 ms | 293 ms | 0.27% | 59 req/s |
| 120 | 869 ms | 4.48 s | 0.21% | 57 req/s |

### Interpretation

- The system scales well up to **~80 concurrent users**.
- Between **80 and 120 users**, the system reaches saturation.
- Throughput stops increasing beyond ~60 req/s.
- Latency increases significantly due to queueing and resource contention.
- Errors begin to appear in the analytics/reporting endpoint under heavy load.

### Estimated System Capacity

- **Comfortable operating range:** up to ~60 concurrent users
- **Maximum capacity:** ~80 concurrent users
- **Overload region:** 100+ concurrent users

---

## Test Environment

Load tests were executed in a local Docker environment with the following services:

- ASP.NET Core API
- MySQL 8.0
- Redis
- Hangfire Worker
- Prometheus
- Grafana
- Elasticsearch + Kibana
- Jaeger

All services were running in Docker containers on a single host machine.  
Therefore, results represent relative system behavior and bottlenecks rather than absolute production capacity.

---

## Conclusion

The system demonstrates strong performance characteristics under moderate load:

- Fully stable at 40 concurrent users with zero errors.
- Scales to 80 concurrent users with:
  - Minimal error rate (0.27%)
  - Acceptable average latency
  - Noticeable tail latency degradation

The primary bottleneck is the analytics/reporting pipeline. At this point in time, the likely culprit is that repositories are injected with a Unit of Work (transaction support for write consistency guarantees), making it impossible to parallelize database calls efficiently.

This will be addressed in the future by:
- Injecting read-heavy repositories with `IDbConnectionFactory`
- Allowing parallel read operations
- Reducing contention and improving response times for analytics endpoints

---

## Recommendations / Next Steps

1. Optimize activity report queries:
   - Add indexes (e.g. date, foreign keys)
   - Profile queries using execution plans

2. Reduce latency spikes:
   - Break large queries into smaller batches
   - Introduce caching where appropriate

3. Improve architecture:
   - Separate read vs write paths (CQRS-lite approach)
   - Remove unnecessary transaction scopes for read operations

4. Additional testing:
   - Ramp tests (gradual increase in load)
   - Stress tests (beyond 80 VUs)
   - Spike tests (sudden bursts)

---