## User Guide

This guide explains how to use the Sales Platform through the browser workspace.
It is written for first-time demo reviewers, testers, and anyone trying to understand how the system is meant to be operated from a user perspective rather than through raw API endpoints.

---

### User Roles

The workspace is intentionally role-aware. Each role sees a different slice of the system.

| Role | What to review |
|------|----------------|
| Admin | Global analytics, team drilldown, product and company administration, report generation |
| Sales Manager | Team performance, direct-report activity, scoped reports |
| Sales Representative | Lead handling, follow-ups, orders, personal reports |

---

### Key Concepts

- **Lead**: A sales opportunity tied to a contact and company.
- **Follow-up**: The core operational task used to move a lead forward.
- **Order**: A confirmed sale created from a won lead.
- **Leaderboard**: A revenue ranking for sales reps in the current quarter.
- **No-Call List**: Compliance protection for contacts or companies that should not be contacted.
- **Focus workspace**: A reviewer-facing drilldown feature that lets admins and managers pivot the whole UI to a specific employee context.

---

### How the Workspace Is Meant to Be Used

The UI is designed to be explored differently depending on the logged-in role.

- **Admin** starts broad, then drills down into managers and reps using **Focus workspace**.
- **Sales Manager** stays team-scoped and reviews direct-report activity.
- **Sales Representative** operates only on their own pipeline, follow-ups, orders, and reports.

The main intent is to show both:

- real operational workflow
- role-based access boundaries

---

### Recommended First Demo Path

#### Admin path

1. Open **Overview** to inspect global analytics, leaderboard, and summary cards.
2. Open **Team** and use **Focus workspace** on a sales manager.
3. Use **Focus workspace** again on a sales rep.
4. Open **Leads** to inspect ownership, status transitions, and conversion readiness.
5. Open **Follow-Ups** to inspect pending work, due-today items, and teammate delegation.
6. Open **Orders** to inspect converted revenue activity.
7. Open **Reports** to request and retrieve an activity report.

#### Sales Manager path

1. Open **Overview** to inspect manager-level analytics.
2. Open **Team** to review direct reports.
3. Use **Focus workspace** on a direct report.
4. Open **Leads**, **Follow-Ups**, and **Orders** to inspect that rep’s activity.
5. Open **Reports** to request a report for one of your reps.

#### Sales Representative path

1. Open **Overview** to inspect your current workload and due-today items.
2. Open **Leads** to review assigned opportunities.
3. Create or update a **Follow-Up** on an open lead.
4. Progress a lead through the workflow and convert it to **Won** when appropriate.
5. Create an **Order** and add **Order Items**.
6. Open **Reports** to request your own activity report.

---

### Business Behaviors Reviewers Should Notice

The live demo is more useful if you know what to look for.

- Closed leads (**Won** or **Lost**) do not accept new follow-ups.
- Follow-ups may be assigned to the lead owner or to a teammate under the same manager.
- Role-based access is strict:
  - sales reps see their own activity
  - managers see their team
  - admins see everything
- Orders drive revenue analytics and leaderboard placement.
- No-Call List restrictions block invalid outreach workflows.
- Product assignment and discount rules are enforced by the backend, not just the UI.

---

### Recommended Reviewer Scenarios

If you are evaluating the demo for product behavior rather than implementation details, these are the best flows to try:

1. Log in as **Admin**, open **Team**, and focus a rep.
2. Inspect **Leads** and confirm that only open leads allow follow-up creation.
3. Open **Follow-Ups** and verify that due items and pending items are role-scoped.
4. Convert a lead to an order and add line items.
5. Open **Overview** and **Orders** to see the resulting commercial impact.
6. Request an activity report and return later to confirm asynchronous background processing.
7. Log in as **Manager** and verify that the same workflows are team-scoped rather than global.
8. Log in as **Sales Rep** and verify that the interface narrows to self-service operations.

---

### Notes for Reviewers

This demo is seeded and intended to be reset periodically.

It is primarily meant to showcase:

- role-based access control
- operational workflow design
- background processing
- analytics and reporting
- production-style deployment discipline

This is not meant to simulate a polished SaaS onboarding flow. It is a reviewer-facing operational workspace intended to surface the system’s backend rules and service interactions clearly.

---

### Related Documentation

- `/docs/02-architecture/business-rules.md` explains why certain actions are allowed or rejected.
- `/docs/02-architecture/architecture-overview.md` explains the system structure.
- `/README.md` contains live demo credentials and deployment notes.
