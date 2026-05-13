# 📐 Business Rules

This document defines the **core domain rules, constraints, and invariants** that govern the behavior of the Sales Platform.  
It describes *how the system behaves* from a business perspective, independent of implementation details.

---

## 🧩 Lead & Contact Lifecycle

### Lead Creation & Contact Reuse
- A Lead is always associated with a Contact.
- When creating a Lead:
  - If the Contact already exists → it is reused
  - Otherwise → a new Contact is created
  - An initial Follow-Up must be scheduled immediately
  - A Lead without a concrete next callback is considered incomplete and is rejected

### Contact Persistence
- Contacts are **NOT DELETED IMPLICITLY**, even after the sales lifecycle ends.
- After a Lead is closed and any No-Call restrictions expire:
  - The Contact becomes eligible for future outreach
  - A new Lead can be created for the same Contact
  - This applies across different Sales Representatives as well

---

## 🚫 No-Call List (NCL)

The No-Call List enforces compliance by restricting outreach to certain Contacts or Companies.

### Company Entries
- Represent permanent restrictions
- Do not have an expiration date
- Typically originate from:
  - Legal requests
  - Explicit “do not contact” demands
  - Prior negative interactions

### Contact Entries
- Can be **temporary or permanent**
- Most commonly include an expiration timestamp

### Cooldown Behavior
- Any interaction with a Contact (lead creation or follow-up):
  - Applies a **30-day cooldown**
  - Refreshes the expiration window from the latest interaction

- If a Contact has:
  - No expiration → treated as permanently restricted
  - An expiration date → becomes eligible again after expiry

---

## 🔄 Lead Lifecycle & Status Transitions

Leads follow a **strict transition model**:

Contacted → Qualified → Won  
&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&nbsp;&nbsp;↘ Lost

### Rules
- Transitions must follow the predefined flow
- Closed states (**Won**, **Lost**) are terminal
- Invalid transitions are rejected by the system

---

## 📞 Follow-Up Driven Behavior

Follow-Ups are the **primary driver of lead progression**.

### Lead Intake Rule
- Lead creation is not considered complete unless the first Follow-Up exists
- The initial callback time is captured during lead logging
- This ensures new Leads enter the system as actionable work, not as passive records

### Completion Effects
Completing a Follow-Up will:
- Update the Lead status based on the outcome
- Update the Contact’s last interaction timestamp
- Refresh the No-Call List cooldown window
- Immediately create an Order when the outcome converts the Lead to **Won**

### Mutation, Notes, And Deletion
- Follow-Ups can be created, updated, and completed by:
  - an Admin
  - the Sales Representative assigned to the Follow-Up
- Sales Managers can view managed Follow-Up activity, but they cannot create, update, complete, or delete Follow-Ups.
- Updating a Follow-Up appends new note text to the existing notes history instead of replacing the prior note body.
- Follow-Ups can be deleted by:
  - an Admin
  - the Lead owner
  - the employee assigned to the Follow-Up
- Follow-Up deletion is soft deletion and remains subject to access guards.

### Qualification Rule
- If a Follow-Up results in a **Qualified** Lead:
  - A new Follow-Up **must** be scheduled
  - Missing follow-up data results in a rejected operation

### Closed Lead Protection
- Leads in **Won** or **Lost** states:
  - Cannot be modified
  - Cannot receive additional Follow-Ups

### Won Lead Order Rule
- A Lead can have **at most one Order**
- Converting a Lead to **Won** enforces Order creation immediately
- Attempting to create a second Order for the same Lead is rejected

### Order Locking Rule
- Orders can be locked or unlocked only by:
  - the Sales Representative who owns the Order
  - an Admin
- Sales Managers can view Orders for their direct reports, but they cannot unlock or lock those Orders unless they are also the owner/admin in the current session.
- When an Order is locked:
  - Order Items remain visible
  - adding Order Items is rejected
  - deleting individual Order Items is rejected
  - bulk-deleting all Order Items is rejected
- Even when an Order is unlocked, Order Item mutations are limited to the Order owner or an Admin. Sales Managers can view managed Orders but cannot change their line items.
- When Order Items are deleted on an unlocked Order, the Order total is recalculated immediately.
- Revenue analytics based on live order totals update immediately. The quarterly leaderboard can lag because it is materialized by a recurring background job.

---

## 📦 Product Assignment Constraint

- A Sales Representative can have a **current product assignment**
- That assignment guides the default product context for outreach and selling workflows
- Orders remain an audit record of what was actually sold at the time of purchase
- Order Items store their own `UnitPrice` so historical orders are not rewritten when Product pricing changes later
- The backend does **not** enforce that every created Order Item must match the Sales Representative's current product assignment
- Leads are owned by a Sales Representative, but Leads themselves are not persisted with a Product association in the current domain model

---

## 💸 Discount Policy

Discounts are constrained by the quantity of items in an order:

| Quantity | Max Discount |
|----------|-------------|
| 1        | 0%          |
| 2        | 10%         |
| 3+       | 20%         |

### Rules
- Discounts exceeding allowed thresholds are rejected
- Validation occurs during order item creation

---

## 📊 Commission Structure

### Sales Representatives
- Base Commission: 5%
- Tier 1 (≥ 10,000 revenue): 7.5%
- Tier 2 (≥ 20,000 revenue): 10%

### Sales Managers
- Based on total team revenue
- Base Commission: 3%
- Tier 1 (≥ 50,000 revenue): 5%
- Tier 2 (≥ 100,000 revenue): 7%

---

## 🔐 Ownership & Access Control

### Sales Representatives
- Can access:
  - Their own Leads
  - Their own Follow-Ups
  - Their own Orders

### Sales Managers
- Can access:
  - Data of their direct reports

### Admins
- Have unrestricted access to all data

### Note
- Access control is enforced through domain-level guard rules
- The real implementation is more granular than this simplified model

---

## ⚠️ Disclaimer

This system is a simplified abstraction of a real-world sales platform based on practical experience.  
It prioritizes clarity of architecture and domain modeling over full enterprise-level complexity.

Its primary purpose is to demonstrate the design and implementation of a complete end-to-end backend system with realistic business constraints.
