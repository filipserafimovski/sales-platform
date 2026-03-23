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

**CQRS Flow Diagram:** `./diagrams/cqrs-flow.png`

Controller receives HTTP request  
↓  
Dispatcher identifies type (Command or Query)  
↓  
Handler executes business logic  
↓  
Handler calls Repository (handwritten SQL)  
↓  
Changes persisted to MySQL (Command) or DTO returned (Query)

**Notes:**  
- Controllers do **not** call repositories directly  
- Dispatcher acts as **central router**  
- Supports logging, metrics, and tracing  

---

## Summary

By combining **CQRS**, **vertical slices**, and a **custom dispatcher**, Sales Platform achieves:

- Clear separation between read and write operations  
- Feature-first organization for maintainability  
- Centralized handler execution for logging, metrics, and authorization  
- Strong demonstration of advanced backend patterns