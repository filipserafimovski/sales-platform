## User Guide

This guide explains how to use the Sales Platform through the browser workspace.
It is written for first-time demo reviewers, testers, and anyone trying to understand how the system is meant to be operated from a user perspective rather than through raw API endpoints.

If you are using the public reviewer deployment, start with [`reviewer-demo.md`](./reviewer-demo.md) for the provisioning flow. This guide starts after you have credentials and are inside the workspace.

---

### User Roles

The workspace is intentionally role-aware. Each role sees a different slice of the system.

| Role | What to review |
|------|----------------|
| Admin | Global analytics, team drilldown, product and company administration, archive cleanup, report generation |
| Sales Manager | Team performance, direct-report activity, scoped reports |
| Sales Representative | Lead handling, follow-ups, orders, personal reports |

---

### Key Concepts

- **Lead**: A sales opportunity tied to a contact and company.
- **Follow-up**: The core operational task used to move a lead forward.
- **Order**: A confirmed sale created from a won lead.
- **Locked Order**: An order whose line items are visible but cannot be added, deleted, or bulk-cleared until the owner or an admin unlocks it.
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
7. Open **Archive** to review restore and permanent deletion controls for archived records.
8. Open **Reports** to request and retrieve an activity report.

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
  - managers see their team but do not mutate follow-ups
  - admins see everything
- Orders drive revenue analytics and leaderboard placement.
- Order line item deletion and bulk clearing recalculate order totals and revenue analytics immediately. The quarterly leaderboard is materialized by a recurring job, so it can lag behind the latest order item changes.
- Locked orders keep their line items visible but block add/delete/bulk-clear workflows until unlocked by the order owner or an admin.
- No-Call List restrictions block invalid outreach workflows.
- Discount rules are enforced by the backend. Product assignment guides the selling workflow, but orders remain audit records of what was actually sold and may include a different catalog product.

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

### What Each Workspace Area Is For

Reviewers usually get more out of the demo once they know why each tab exists operationally.

#### Overview

This is the fastest way to understand the state of the business or the currently focused workspace.

- **Admin** uses it to inspect overall revenue, leaderboard movement, company concentration, industry distribution, and broad sales activity.
- **Sales Manager** uses it to review team-level performance and drill into direct-report output.
- **Sales Rep** uses it as a personal workload and performance snapshot, especially for due-today follow-ups and recent revenue impact.

The point of this page is not just dashboards for the sake of dashboards. It is meant to show how operational actions taken elsewhere in the system eventually surface as measurable business outcomes.

#### Team

This tab provides organizational visibility.

- **Admin** can review managers and sales reps across the organization, then use **Focus workspace** to pivot the whole UI into a manager or rep context.
- **Sales Manager** can review only their direct reports.
- **Sales Rep** does not see this page because they do not manage anyone and should not have organization-wide visibility.

The value here is not editing personnel data. It is quickly understanding who owns what, how the hierarchy is shaped, and how scoped access changes the rest of the workspace.

#### Leads

This is the core sales workflow surface.

- Leads are tracked by status so reps and reviewers can see where opportunities currently sit in the pipeline.
- The detail drawer is where the workflow becomes more concrete: status transitions, follow-up timeline, conversion readiness, and eventual order creation.
- Open leads are the ones worth working. Closed leads demonstrate that backend business rules continue to protect the workflow even if the UI tries to do something invalid.

In practical terms, this tab exists so sales reps can move opportunities forward instead of losing them in notes or spreadsheets.

#### Follow-Ups

This tab exists to prevent missed callbacks, forgotten outreach, and revenue leakage caused by poor operational discipline.

- **Due today** gives reps an immediate list of work that should not be missed.
- **Pending queue** helps them see what is coming and prepare for future outreach.
- Follow-ups can also be assigned to a teammate under the same manager, which demonstrates delegated execution without breaking ownership boundaries.
- Updating a follow-up appends new notes to the existing note history instead of silently replacing the original context.
- Follow-ups can be created, updated, and completed by admins or by the assigned sales rep within the allowed ownership scope.
- Follow-ups can be deleted by an admin, the lead owner, or the assigned employee, while managers retain read-only visibility into managed follow-up activity.

This is one of the most important workflow tabs because missed follow-ups directly translate to missed sales opportunities.

#### Orders

Orders are the commercial proof that a lead actually converted.

- Reviewers can inspect who closed the business, when it closed, and how much revenue it produced.
- Sales reps can use it as an audit trail of their contribution.
- Managers and admins can use it to understand whether pipeline activity is translating into actual revenue.
- Order items can be added, deleted one by one, or cleared in bulk while the order is unlocked.
- The lock icon freezes the order items section. Only the order owner or an admin can lock or unlock an order; managers may still view managed orders but cannot unlock someone else's order.

The page is intentionally simple: it is there to verify conversion outcomes and revenue contribution, not to simulate a full ERP.

#### Products

Products remain visible even though each sales rep has an assigned selling product.

That is deliberate.

- In a real conversation, a prospect may become more interested in a different product than the one originally being pitched.
- This tab gives users a quick browse/reference surface for what else the organization sells.
- Admins can also create products, which demonstrates role-gated administrative capability.

The idea is not that every rep sells everything all the time. The point is that the product catalog is discoverable when a conversation shifts direction.

#### Companies

This tab gives context around where business already exists and where more opportunities may be found.

- Existing company relationships can signal expansion opportunity.
- If product X was already sold into company Y, there may be other contacts inside that same company worth approaching.
- Company details include backend-backed contact search so reviewers can check whether a person is still associated with that company beyond the current page of contacts.
- Admins can create companies, while other roles mainly use the page for context and lookup.

It is also useful for reviewers because it ties together contacts, leads, and commercial outcomes in a way that feels more operationally grounded than isolated test records.

#### No-Call List

This is the compliance surface.

- It shows contacts or companies that should not be contacted.
- Search exists so a sales rep can quickly check whether a person or company is blocked before attempting outreach or lead creation.
- The point is to demonstrate that compliance constraints are part of the workflow, not an afterthought.

Operationally, this tab exists to prevent bad outreach and the downstream compliance problems that come with contacting someone who should be left alone.

#### Reports

This tab demonstrates asynchronous reporting and performance review workflows.

- Activity reports can be requested for a sales rep and later downloaded as CSV once background processing completes.
- The reports are useful for reviewing outreach activity, follow-up discipline, and closed business over a selected period.
- From a management perspective, this is the kind of output that supports performance conversations, coaching, and sales mentorship.

From an engineering perspective, it also shows that report generation is not being done synchronously in the request path.

#### Archive

This admin-only tab is the cleanup surface for records that were already removed from operational views.

- Restore actions clear the archive marker on the selected record only.
- Permanent deletion is irreversible and removes the archived record through backend-enforced dependency cleanup.
- Historical reports or copied summaries may still contain old text by design, while operational views and derived analytics follow the current database state.

---

### Notes for Reviewers

This demo is seeded and intended to be reset periodically.

It is primarily meant to showcase:

- a compact shadcn/ui browser workspace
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
- `/README.md` contains the high-level project overview and deployment notes.
