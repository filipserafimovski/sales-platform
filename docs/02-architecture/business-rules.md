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

---

## 📦 Product Assignment Constraint

- Each Sales Representative is assigned **exactly one Product** at any given time
- All Leads and Orders created by that Sales Representative:
  - Must be associated with that Product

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
