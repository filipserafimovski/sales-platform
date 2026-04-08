# CQRS & Dispatcher

This document explains how **Sales Platform** implements **CQRS (Command Query Responsibility Segregation)** combined with a **custom dispatcher**, showing how commands and queries are handled in vertical slices.

Refer to the flow diagram:  
- CQRS flow: `./diagrams/cqrs-flow.png`  

---

## 1. CQRS Overview

**CQRS Principle:** Separate operations that **modify state** (commands) from operations that **read state** (queries).  

- **Commands:**  
  - Represent actions that change system state  
  - Example: `ReassignEmployeeCommand`, `GenerateMonthlySummaryCommand`  

- **Queries:**  
  - Represent read-only requests  
  - Example: `GetLeaderboardsQuery`, `GetActiveLeadsQuery`  

**Benefits:**  
- Isolates write and read concerns  
- Enables independent optimization for queries (caching, projections)  
- Simplifies validation, authorization, and transactions per feature  

---

## 2. Dispatcher Pattern

The **dispatcher** routes commands and queries to the correct handler:

HTTP Request  
→ Controller  
→ Dispatcher  
→ Command / Query Handler  
→ Repository (MySQL)

**Key Points:**  
- Decouples controller logic from business rules  
- Provides a single entry point for commands and queries  
- Allows centralized logging, metrics, and authorization enforcement  

---

## 3. Handler Pattern

Each command or query has a **dedicated handler**:

Command/Query → Handler → Repository → MySQL

- **Responsibilities of a Handler:**  
  - Validate input  
  - Enforce authorization rules  
  - Handle business logic  
  - Persist changes via repository (for commands)  
  - Return DTOs (for queries)  

**Vertical Slice Example:**  

Features/  
 └── Leads/  
     ├── Commands/  
     │   └── CreateLeadCommand.cs  
     ├── Queries/  
     │   └── GetActiveLeadsQuery.cs  
     ├── Handlers/  
     │   ├── CreateLeadCommandHandler.cs  
     │   └── GetActiveLeadsQueryHandler.cs  
     ├── DTOs/  
     └── Validators/

- Each slice is **self-contained** and does not depend on other slices.

---

## 4. Authorization Enforcement

- Authorization is **applied inside handlers**, not in controllers.  
- This ensures that all access control logic is **feature-specific and consistent**, even when commands are called from background jobs or recurring tasks.  

For example, handlers for queries concerning leads might do
```csharp
public static void EnsureCanViewLead(ICurrentUser user, Lead lead)
{
    switch (user.Role)
    {
        case EmployeeRole.Admin or EmployeeRole.SalesManager:
        case EmployeeRole.SalesRep when user.EmployeeId == lead.SalesRepId:
            return;
        default:
            throw new ForbiddenException("You do not own this lead.");
    }
}
```

---

## 5. Transaction Handling

- **Commands:** Wrap repository calls in transactions to ensure atomic changes.  
- **Queries:** Read-only, no transaction required.  
- Transactions are scoped per handler, ensuring **feature isolation**.  

---

## 6. Repository Usage

- Handlers interact with a **handwritten data access layer** using `MySqlConnector`.  
- **No ORM** is used to:  
  - Optimize queries precisely  
  - Avoid hidden behaviors  
  - Demonstrate deep understanding of SQL and transactions  

Example:
```csharp
public async Task<long> Create(Product product, CancellationToken cancellationToken)
{
    var sql = $"""
        INSERT INTO operations_Products (Name, Description, Price, CreatedAt)
        VALUES (@name, @description, @price, @createdAt);
        SELECT LAST_INSERT_ID();
        """;

    await using var cmd = CreateCommand(sql);
    cmd.AddParameter("@name", product.Name);
    cmd.AddParameter("@description", product.Description);
    cmd.AddParameter("@price", product.Price);
    cmd.AddParameter("@createdAt", product.CreatedAt);

    var result = await cmd.ExecuteScalarAsync(cancellationToken);
    return Convert.ToInt64(result);
}
```

---

## 7. Why Not MediatR

- Avoids framework abstraction hiding core logic  
- Provides complete control over:  
  - Handler invocation  
  - Validation  
  - Authorization  
  - Transactions  
- Keeps the app review-friendly: you can explain every step of the mediator flow  

---

## 8. Command / Query Flow

**CQRS Flow Diagram:**

```mermaid
flowchart TD
    A[Controller receives HTTP request]
    B[Dispatcher identifies type]

    A --> B

    B -->|Command| C1[Command Handler]
    B -->|Query| C2[Query Handler]

    C1 --> D1[Repository (SQL)]
    D1 --> E1[Persist to MySQL]

    C2 --> D2[Repository (SQL)]
    D2 --> E2[Return DTO]
```

**Notes:**  
- Controllers do **not** call repositories directly  
- Dispatcher acts as **central router**  
- Supports logging, metrics, and tracing  

---

## 9. Repository and Connection Strategy

The platform uses two different data access strategies depending on the use case:  
**transactional domain operations** vs **analytics/reporting operations**.

### Domain Repositories (DDD Aggregates)

Each aggregate has a single repository (e.g., `LeadRepository`, `OrderRepository`, `ProductRepository`) that is used by both **command handlers** and **query handlers**.

These repositories:
- Operate on domain entities
- Are scoped per aggregate (DDD style)
- Use the **Unit of Work** to share a single database connection and transaction
- Are used for all operations that modify domain state
- Can also be used for simple queries related to that aggregate

This ensures that:
- Commands are executed inside a transaction
- Multiple repository operations can be committed atomically
- Domain invariants remain consistent

**Pattern:**
Handler → UnitOfWork → Repository → MySQL

---

### Analytics Repository (Non-Transactional / Reporting)

Analytics and reporting queries use a different approach.

The `AnalyticsRepository`:
- Uses `IDbConnectionFactory` directly
- Opens and closes a connection per operation
- Does **not** use the Unit of Work
- Executes aggregation queries, reports, and projections
- Writes to analytics tables (leaderboards, monthly summaries) using independent operations

This is intentional because analytics operations:
- Are not part of domain transactions
- Often run as background jobs or scheduled tasks
- Use heavy aggregation queries that should not share the same transaction as domain writes
- May read large datasets and should not hold open transactional connections

**Pattern:**
Handler / Background Job → AnalyticsRepository → MySQL

---

### Why Two Approaches?

This separation prevents long-running analytics queries from:
- Holding open transactional connections
- Blocking domain operations
- Increasing lock contention
- Slowing down the main application workflow

This design follows a common CQRS approach where:
- The **write model** uses repositories + Unit of Work
- The **read/reporting model** uses optimized SQL and independent connections

---

### Example: Monthly Summary Generation and Parallel Queries

The separation between transactional repositories (Unit of Work) and the AnalyticsRepository enabled an important optimization when generating the monthly summary.

The `GetMonthlySummaryHandler` needs to gather multiple independent analytics datasets, for example:
- Revenue by sales rep
- Revenue by company
- Revenue by industry
- Leaderboard data
- Average follow-ups
- Logged leads statistics

These queries are independent and can be executed in parallel to reduce total processing time.

However, MySQL connections (via MySqlConnector) do not support multiple concurrent operations on the same connection. Attempting to run multiple queries in parallel on a shared Unit of Work connection results in errors such as:

> "This MySqlConnection is already in use. See https://mysqlconnector.net/conn-reuse"

If the analytics queries were executed through repositories that shared the Unit of Work connection, the queries would have to run sequentially, significantly slowing down summary generation.

Because the AnalyticsRepository uses an `IDbConnectionFactory` and opens a new connection per operation, the handler can safely run queries in parallel:

```csharp
var revenueByRepTask = analyticsRepository.GetRevenueBySalesRep(...);
var revenueByCompanyTask = analyticsRepository.GetRevenueByCompany(...);
var revenueByIndustryTask = analyticsRepository.GetRevenueByIndustry(...);
var leaderboardTask = analyticsRepository.GetLeaderboardRows(...);
var avgFollowUpsTask = analyticsRepository.GetAverageFollowUpsUntilDecision(...);

await Task.WhenAll(
    revenueByRepTask,
    revenueByCompanyTask,
    revenueByIndustryTask,
    leaderboardTask,
    avgFollowUpsTask
);
```

Each query uses its own connection, allowing true parallel execution without connection conflicts.

This is one of the reasons analytics and reporting queries are separated from the transactional Unit of Work and use a dedicated AnalyticsRepository with its own connection factory.

---

## Summary

By combining **CQRS**, **vertical slices**, and a **custom dispatcher**, Sales Platform achieves:

- Clear separation between read and write operations  
- Feature-first organization for maintainability  
- Centralized handler execution for logging, metrics, and authorization  
- Strong demonstration of advanced backend patterns