# Background Jobs

This document explains how **Sales Platform** implements background processing using **Hangfire**, including topology, job types, idempotency, and example jobs.

Refer to the Hangfire topology diagram: [`../diagrams/hangfire-topology.png`](../diagrams/hangfire-topology.png)

---

## 1. Hangfire Topology

The system uses a **distributed Hangfire setup** with three main roles:

| Component      | Role |
|----------------|------|
| API            | Hangfire client (enqueue jobs) |
| Orchestrator   | Recurring job client (schedules recurring jobs) |
| Worker         | Hangfire server (executes jobs) |
| Redis          | Hangfire job storage and queueing |
| MySQL          | System of record |

**Flow Overview:**

1. API receives a request that triggers a background job  
2. API enqueues the job into Redis  
3. Worker picks up jobs from Redis and executes them  
4. Orchestrator schedules recurring jobs and enqueues them  
5. Jobs execute **commands or queries routed via the dispatcher**  
6. The **current user context** for background jobs is a `SystemUser`:

```csharp
public class SystemCurrentUser : ICurrentUser
{
    public long EmployeeId => 0;
    public EmployeeRole Role => EmployeeRole.Admin;
}
```

This ensures system-triggered operations have **full privileges** while remaining traceable.

---

## 2. Job Types

- **Fire-and-forget jobs:** Triggered by API endpoints; executed once as soon as possible  
- **Recurring jobs:** Scheduled by the Orchestrator; executed on a defined interval (daily, weekly, monthly, quarterly)

---

## 3. Job Execution Pattern

- Jobs are **thin entry points**  
- All business logic is executed via **commands/queries dispatched through the application layer**  
- Handlers enforce **business rules, authorization, and logging**  
- This ensures consistency and avoids duplicating logic

**Example:**

```csharp
await dispatcher.Send(new GenerateMonthlySummaryCommand());
```

- Dispatcher routes the command to the correct handler  
- Handler interacts with repositories to perform operations  
- Jobs themselves contain minimal logic  

---

## 4. Implemented Jobs

| Job                          | Trigger | Description |
|-------------------------------|--------|------------|
| Clear Inactive Leads          | Recurring | Marks leads as `Lost` if no activity occurred within a defined inactivity window |
| Clear Expired No-Call Entries | Recurring | Deletes expired entries from the compliance No-Call List |
| Generate Monthly Summary      | Recurring | Aggregates analytics for the previous month into `analytics_MonthlySummaries` |
| Update Quarterly Leaderboard  | Recurring | Aggregates revenue per employee for the current quarter, upserting into `analytics_Leaderboard` |
| Reassign Employees            | API | Bulk reassigns employees from one manager to another |
| Generate Activity Report      | API | Generates CSV reports of employee activity under `/reports` |

**Notes:**

- Jobs run under the `SystemCurrentUser` context  
- Jobs delegate all work to commands/queries through the dispatcher  
- Handlers encapsulate all business logic, making jobs thin and reusable  

---

## 5. Idempotency Strategy

All jobs are safe for re-execution:

- **SQL Idempotency:** Use `INSERT ... ON DUPLICATE KEY UPDATE` or deterministic `UPDATE` statements  
- **Time Window Constraints:** Jobs operate on well-defined periods (previous month, current quarter)  
- **Stateless Execution:** Jobs derive state from the database; no in-memory assumptions  

---

## 6. Design Principles

1. **Non-blocking API:** Heavy operations run asynchronously to maintain low API latency  
2. **Vertical Slice Integration:** All jobs execute through the application layer ensuring business rules and logging are consistent  
3. **Thin Jobs, Fat Handlers:** Jobs are entry points only; all logic resides in handlers  
4. **Explicit Scheduling:** Recurring jobs are centrally registered and version-controlled via `RecurringJobRegistrar`  

---

## 7. When to Use Background Jobs

Background jobs are preferred for operations that:

- Are **not required to complete synchronously**  
- Affect **many rows** or perform bulk updates  
- Can introduce **latency or locking**  
- Require **retryability**  
- Are part of a **time-based workflow**  

---

## Summary

The background processing subsystem is designed to:

- Keep the API responsive  
- Enable scalable data processing  
- Support time-based automation  
- Maintain architectural consistency across services  

All jobs delegate work to handlers via the dispatcher and run under the `SystemCurrentUser` context, ensuring safe, consistent, and traceable operations.