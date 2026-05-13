# Database Schema

This document explains the **Sales Platform database design**, including core tables, relationships, soft deletion, analytics tables, and compliance enforcement.

Refer to the ERD diagram: [`../diagrams/database-erd.png`](../diagrams/database-erd.png)

---

## 1. Core Tables

### Employees (`operations_Employees`)

- Stores all employees: sales representatives, managers, and admins  
- Self-referencing foreign key for managers (`ManagerId`)  
- Tracks currently assigned product (`CurrentProductId`)  
- Soft delete / deactivation via `IsActive`  
- Roles: `0=SalesRep`, `1=SalesManager`, `2=Admin`  

### Companies (`operations_Companies`)

- Stores companies that can have contacts, leads, and orders  
- Industry is enumerated (`0=Tech`, `1=Finance`, etc.)  
- Stores `CustomIndustryName` when `Industry=Other`; generated `CustomIndustryKey` supports normalized uniqueness for `(Name, Industry, CustomIndustryName)`  
- Soft delete via `IsDeleted`  
- Unique constraint on normalized company identity  

### Products (`operations_Products`)

- Stores products available for sale  
- Soft delete via `IsDeleted`  
- Indexed by name for quick lookup

### Contacts (`sales_Contacts`)

- Stores individuals within a company  
- Created by an employee  
- Soft delete via `IsDeleted`  
- Foreign keys:
  - `CompanyId` → `operations_Companies`  
  - `CreatedBy` → `operations_Employees`

### Leads (`sales_Leads`)

- Represents a sales opportunity for a contact  
- Linked to `SalesRepId` and `ContactId`  
- Soft delete via `IsDeleted`  
- Status enumerated: `0=New`, `1=Contacted`, `2=Qualified`, `3=Lost`, `4=Won`

### FollowUps (`sales_FollowUps`)

- Represents scheduled follow-ups for a lead  
- Assigned to an employee  
- Soft delete via `IsDeleted`  
- Tracks completion via `CompletedAt`

### Orders (`operations_Orders`)

- Linked to a `Lead` and `SalesRep`  
- Tracks total amount of order  
- `IsLocked` prevents line item mutation while preserving visibility  
- Soft delete via `IsDeleted`

### OrderItems (`operations_OrderItems`)

- Line items of orders  
- References `Orders` and `Products`  
- Supports quantity, unit price, and discount percentage  
- Item removal is a hard delete; order totals are recalculated after item mutations  
- On order deletion, items cascade

---

## 2. Compliance: No-Call List (`sales_NoCallList`)

- Stores contacts or companies that **cannot be called** for compliance reasons  
- Either `ContactId` or `CompanyId` must be provided  
- Foreign keys ensure integrity:
  - `ContactId` → `sales_Contacts`  
  - `CompanyId` → `operations_Companies`  
  - `CreatedBy` → `operations_Employees`  
- Optional expiration (`ExpiresAt`) for temporary restrictions  
- Enforced via business logic in the application layer

---

## 3. Analytics Tables

### Monthly Summaries (`analytics_MonthlySummaries`)

- Stores precomputed monthly analytics snapshots  
- Columns:
  - `Year` / `Month`  
  - `GeneratedAt` timestamp  
  - `Payload` (JSON) containing aggregate metrics  
- **Why materialized:** Precomputing monthly summaries avoids expensive queries on large datasets during reporting

### Leaderboard (`analytics_Leaderboard`)

- Tracks revenue per employee for a given period  
- Columns:
  - `PeriodStart` / `PeriodEnd`  
  - `EmployeeId`  
  - `Revenue`  
- **Why materialized:** Aggregated leaderboards improve performance and simplify API queries

---

## 4. Relationships Overview

- Employees → self-reference for manager hierarchy  
- Employees → Leads, Orders, FollowUps, Contacts (created/assigned)  
- Companies → Contacts → Leads → FollowUps → Orders → OrderItems  
- Products → OrderItems  
- NoCallList references either Contact or Company for compliance  
- Soft delete columns (`IsActive`, `IsDeleted`) applied across most operational tables; `operations_OrderItems` is hard-deleted when items are removed

---

## 5. Soft Delete Strategy

- Operational tables (Companies, Products, Contacts, Leads, FollowUps, Orders) include `IsDeleted`; employees use `IsActive`  
- Soft deletion ensures historical data is retained for analytics, auditing, and reporting  
- Queries typically filter out deleted records via `WHERE IsDeleted=0` or `IsActive=1`
- `operations_OrderItems` is the exception: line-item removal uses hard delete and then recalculates the parent order total.

---

## 6. ERD Diagram

Refer to: [`../diagrams/database-erd.png`](../diagrams/database-erd.png)

- Shows all core tables, relationships, and foreign key constraints  
- Highlights which tables use soft delete  
- Includes analytics and compliance tables

---

## Summary

The Sales Platform database is designed for:

- **Operational efficiency:** Normalized core tables with appropriate indexes  
- **Historical integrity:** Soft deletion preserves past records  
- **Analytics readiness:** Materialized summaries and leaderboards for fast reporting  
- **Compliance enforcement:** NoCallList ensures legal constraints are maintained  
- **Scalability:** Clear relationships and indexed columns support efficient queries and joins
