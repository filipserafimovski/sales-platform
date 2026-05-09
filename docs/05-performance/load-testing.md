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
./infrastructure/scripts/run-load-test.sh <LEADS_VUS> <NOCALL_VUS> <REPORT_VUS>
```

### Example

```
./infrastructure/scripts/run-load-test.sh 40 20 20
```

This will start:
- 40 VUs hitting `/api/leads/by-salesrep/1`
- 20 VUs hitting `/api/nocalllist`
- 20 VUs hitting `/api/analytics/activity-report`

### Defaults

If no parameters are provided:

```
./infrastructure/scripts/run-load-test.sh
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

The primary bottleneck was identified as the analytics query, which performed a UNION across multiple tables with ORDER BY on a date column. This was later optimized by adding composite indexes and moving sorting to the application layer.

---

## Performance Optimization

After running load tests with realistic data volumes, the analytics report endpoint showed high latency under concurrency. The primary cause was identified as the analytics SQL query.

### Root Cause

The activity report query performs a `UNION ALL` across multiple tables and originally included an `ORDER BY` on a date column.  
Under concurrent load, this caused MySQL to:

- Create temporary tables
- Perform file sorting
- Increase query execution time significantly

Additionally, some filters and joins were not using optimal composite indexes, leading to unnecessary row scans.

### Optimizations Applied

1. Added composite indexes to match query filters and joins:
   - `(SalesRepId, CreatedAt)` on `sales_Leads`
   - `(LeadId, CreatedAt)` on `operations_Orders`
   - `(LeadId, CompletedAt)` on `sales_FollowUps`

2. Removed `ORDER BY` from the SQL query.

3. Moved sorting to the application layer (C#) after retrieving the data.

### Performance Improvement (80 Concurrent Users)

| Metric | Before Optimization | After Optimization |
|-------|--------------------|-------------------|
| Average Response Time | 1.5 s | 0.71 s |
| Median Response Time | 0.85 s | 0.30 s |
| P95 Response Time | 4.34 s | 1.93 s |
| Requests per Second | 28 | 41.5 |
| Error Rate | 0.86% | 0.42% |

### Result

These changes significantly reduced database load and improved overall system performance:

- P95 latency reduced by ~55%
- Average response time reduced by ~53%
- Throughput increased by ~48%
- Error rate reduced under load

This demonstrates the importance of proper indexing and minimizing database sorting operations when handling analytics queries under concurrent workloads.

The current repository design also reflects this optimization direction:

- analytics and reporting queries run through a dedicated read-side repository
- those reads use short-lived independent database connections
- write-side repositories continue to use the scoped unit-of-work connection for coordinated transactional work

This separation matters under concurrent dashboard/report workloads because multiple analytics queries can run without contending for a single scoped transactional connection.

---

## Recommendations / Next Steps

1. Optimize activity report queries:
   - Add indexes (e.g. date, foreign keys)
   - Profile queries using execution plans

2. Reduce latency spikes:
   - Break large queries into smaller batches
   - Introduce caching where appropriate

3. Improve architecture:
   - Continue formalizing the existing CQRS-lite split between read-side analytics queries and write-side transactional repositories
   - Keep read-heavy analytics/reporting endpoints off the scoped transactional unit-of-work path unless a real consistency requirement justifies it

4. Additional testing:
   - Ramp tests (gradual increase in load)
   - Stress tests (beyond 80 VUs)
   - Spike tests (sudden bursts)

---
