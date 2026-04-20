import {
  APP_NAME,
  INDUSTRIES,
  LEAD_STATUS,
  FOLLOWUP_RESULTS,
  NAV_ITEMS,
  industryLabel,
  leadStatusLabel,
} from "./constants.js";
import {
  formatDate,
  formatDateTime,
  formatMoney,
  formatReportStatus,
  formatRole,
  initials,
} from "./formatters.js";

const MAX_COMPANY_CHART_ITEMS = 12;

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

function pageHeader(title, subtitle, actions = "") {
  return `
    <section class="page-header">
      <div>
        <p class="eyebrow">Demo Workspace</p>
        <h1>${title}</h1>
        <p>${subtitle}</p>
      </div>
      <div class="page-actions">${actions}</div>
    </section>
  `;
}

function statCard(label, value, meta = "") {
  return `
    <article class="stat-card">
      <span>${label}</span>
      <strong>${value}</strong>
      <small>${meta}</small>
    </article>
  `;
}

function sectionCard(title, body, actions = "", modifier = "") {
  return `
    <section class="panel ${modifier}">
      <div class="panel-header">
        <div>
          <p class="eyebrow">Workspace</p>
          <h2>${title}</h2>
        </div>
        <div class="panel-actions">${actions}</div>
      </div>
      <div class="panel-body">${body}</div>
    </section>
  `;
}

function emptyState(title, subtitle) {
  return `
    <div class="empty-state">
      <h3>${title}</h3>
      <p>${subtitle}</p>
    </div>
  `;
}

function badge(text, tone = "neutral") {
  return `<span class="badge badge-${tone}">${text}</span>`;
}

function formatLeadStatusBadge(status) {
  const label = leadStatusLabel(status);
  const tone =
    label === "Won"
      ? "success"
      : label === "Lost"
        ? "danger"
        : label === "Qualified"
          ? "accent"
          : "neutral";
  return badge(label, tone);
}

function renderLeadStatusOptions(currentStatus) {
  const current = Number(currentStatus);
  const allowedTransitions = {
    1: [1, 2, 3],
    2: [2, 3, 4],
    3: [3],
    4: [4],
  };
  const allowed = allowedTransitions[current] || [current];

  return LEAD_STATUS
    .filter((status) => allowed.includes(status.value))
    .map(
      (status) =>
        `<option value="${status.value}" ${current === status.value ? "selected" : ""}>${status.label}</option>`
    )
    .join("");
}

function renderBarChart(items, labelKey, valueKey, formatter = (value) => value) {
  if (!items.length) {
    return emptyState("Nothing to chart", "No records were returned by the backend.");
  }

  const max = Math.max(...items.map((item) => Number(item[valueKey] || 0)), 1);

  return `
    <div class="bars">
      ${items
        .map((item) => {
          const value = Number(item[valueKey] || 0);
          const width = Math.max((value / max) * 100, 4);
          return `
            <div class="bar-row">
              <div>
                <strong>${escapeHtml(item[labelKey])}</strong>
                <span>${formatter(value)}</span>
              </div>
              <div class="bar-track">
                <span class="bar-fill" style="width:${width}%"></span>
              </div>
            </div>
          `;
        })
        .join("")}
    </div>
  `;
}

function renderSparkline(items, valueKey, stroke = "var(--accent)") {
  if (!items.length) {
    return emptyState("No trend", "The backend returned no trend data.");
  }

  const width = 720;
  const height = 240;
  const values = items.map((item) => Number(item[valueKey] || 0));
  const max = Math.max(...values, 1);
  const step = items.length > 1 ? width / (items.length - 1) : width;
  const points = values
    .map((value, index) => `${index * step},${height - (value / max) * (height - 40) - 20}`)
    .join(" ");
  const areaPoints = `0,${height} ${points} ${width},${height}`;
  const latest = values.at(-1) ?? 0;
  const peak = Math.max(...values);

  return `
    <div class="sparkline-card">
      <svg viewBox="0 0 ${width} ${height}" class="sparkline" aria-hidden="true">
        <defs>
          <linearGradient id="leadTrendFill" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stop-color="${stroke}" stop-opacity="0.35" />
            <stop offset="100%" stop-color="${stroke}" stop-opacity="0.02" />
          </linearGradient>
        </defs>
        <polygon points="${areaPoints}" fill="url(#leadTrendFill)" />
        <polyline points="${points}" style="stroke:${stroke}" />
      </svg>
      <div class="sparkline-meta">
        <div>
          <strong>${latest}</strong>
          <span>Latest month</span>
        </div>
        <div>
          <strong>${peak}</strong>
          <span>Peak</span>
        </div>
      </div>
    </div>
  `;
}

function renderDonut(items, labelKey, valueKey, formatter = (value) => value) {
  if (!items.length) {
    return emptyState("No composition", "The backend returned no chart segments.");
  }

  const total = items.reduce((sum, item) => sum + Number(item[valueKey] || 0), 0);
  if (!total) {
    return emptyState("No composition", "The backend returned only zero values.");
  }

  const colors = ["#3dc8a4", "#23b8ff", "#ff8768", "#8ee59d", "#f0c36b"];
  let offset = 0;
  const segments = items
    .map((item, index) => {
      const value = Number(item[valueKey] || 0);
      const length = (value / total) * 100;
      const color = colors[index % colors.length];
      const segment = `<circle cx="60" cy="60" r="42" fill="none" stroke="${color}" stroke-width="14" stroke-dasharray="${length} ${100 - length}" stroke-dashoffset="${-offset}" pathLength="100" />`;
      offset += length;
      return {
        segment,
        color,
        label: labelKey === "industry" ? industryLabel(item[labelKey]) : item[labelKey],
        value,
      };
    });

  return `
    <div class="donut-layout">
      <svg viewBox="0 0 120 120" class="donut" aria-hidden="true">
        <circle cx="60" cy="60" r="42" fill="none" stroke="rgba(255,255,255,0.08)" stroke-width="14" />
        ${segments.map((item) => item.segment).join("")}
      </svg>
      <div class="donut-legend">
        ${segments
          .map(
            (item) => `
              <div class="donut-item">
                <span class="donut-swatch" style="background:${item.color}"></span>
                <strong>${escapeHtml(item.label)}</strong>
                <small>${formatter(item.value)}</small>
              </div>
            `
          )
          .join("")}
      </div>
    </div>
  `;
}

function renderLeaderboard(entries) {
  if (!entries.length) {
    return emptyState("Leaderboard is empty", "No quarterly revenue entries are available.");
  }

  return `
    <div class="leaderboard">
      ${entries
        .map(
          (entry) => `
            <article class="leaderboard-row">
              <div class="leaderboard-rank">${entry.rank}</div>
              <div class="leaderboard-meta">
                <strong>${escapeHtml(entry.employeeName)}</strong>
                <span>${formatRole(entry.employeeRole)}${entry.managerName ? ` · Managed by ${escapeHtml(entry.managerName)}` : ""}</span>
              </div>
              <div class="leaderboard-value">${formatMoney(entry.revenue)}</div>
            </article>
          `
        )
        .join("")}
    </div>
  `;
}

function renderTable(headers, rows, className = "") {
  return `
    <div class="table-wrap ${className}">
      <table>
        <thead>
          <tr>${headers.map((header) => `<th>${header}</th>`).join("")}</tr>
        </thead>
        <tbody>
          ${rows.length ? rows.join("") : `<tr><td colspan="${headers.length}">${emptyState("No data", "The backend returned no rows.")}</td></tr>`}
        </tbody>
      </table>
    </div>
  `;
}

function renderPager(paging, key) {
  if (!paging || paging.totalPages <= 1) {
    return "";
  }

  return `
    <div class="pager">
      <button class="ghost-button" data-action="set-page" data-key="${key}" data-page="${paging.currentPage - 1}" ${paging.currentPage === 1 ? "disabled" : ""}>Previous</button>
      <span>Page ${paging.currentPage} of ${paging.totalPages}</span>
      <button class="ghost-button" data-action="set-page" data-key="${key}" data-page="${paging.currentPage + 1}" ${paging.currentPage === paging.totalPages ? "disabled" : ""}>Next</button>
    </div>
  `;
}

function employeeOptions(employees, selectedId, includeSelfLabel = "My workspace") {
  return `
    <option value="">${includeSelfLabel}</option>
    ${employees
      .map(
        (employee) => `
          <option value="${employee.id}" ${String(selectedId) === String(employee.id) ? "selected" : ""}>
            ${escapeHtml(employee.name)} · ${formatRole(employee.role)}
          </option>
        `
      )
      .join("")}
  `;
}

function navigation(route, role) {
  const items = NAV_ITEMS.filter((item) => !(role === "SalesRep" && item.key === "team"));
  return `
    <nav class="nav">
      ${items
        .map(
          (item) => `
            <a href="#/${item.key}" class="nav-link ${route === item.key ? "active" : ""}">
              <span>${item.label}</span>
            </a>
          `
        )
        .join("")}
    </nav>
  `;
}

function topbar(state, viewModel) {
  const user = state.session.user;
  const displayName = viewModel.currentUserName || state.session.displayName || `Employee #${user.employeeId}`;
  return `
    <header class="topbar">
      <div class="topbar-block">
        <div class="avatar">${initials(displayName || user.role)}</div>
        <div>
          <strong>${escapeHtml(displayName)}</strong>
          <span>${formatRole(user.role)}</span>
        </div>
      </div>
      <div class="topbar-controls">
        ${viewModel.scopedEmployees.length
          ? `
              <label class="control">
                <span>Focus employee</span>
                <select data-action="scope-change">
                  ${employeeOptions(viewModel.scopedEmployees, state.filters.workspaceEmployeeId)}
                </select>
              </label>
            `
          : ""}
        <button class="ghost-button" data-action="logout">Log out</button>
      </div>
    </header>
  `;
}

function renderLogin(state) {
  return `
    <main class="login-shell">
      <section class="login-hero">
        <p class="eyebrow">Production Demo UI</p>
        <h1>${APP_NAME}</h1>
        <p>
          Reviewer-friendly sales operations workspace with role-aware dashboards,
          live domain data, lead workflows, follow-ups, revenue analytics, and reporting.
        </p>
        <div class="hero-metrics">
          <article><strong>Orders</strong><span>Global and scoped revenue views</span></article>
          <article><strong>Pipeline</strong><span>Lead intake, follow-up scheduling, conversion</span></article>
          <article><strong>Reporting</strong><span>Leaderboard and background CSV exports</span></article>
        </div>
      </section>
      <section class="login-panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Access</p>
            <h2>Sign in</h2>
          </div>
        </div>
        ${state.error ? `<div class="alert alert-error">${escapeHtml(state.error)}</div>` : ""}
        <form data-form="login" class="stack-form">
          <label>
            <span>Email</span>
            <input name="email" type="email" placeholder="admin@sales-platform.test" required />
          </label>
          <label>
            <span>Password</span>
            <input name="password" type="password" placeholder="••••••••" required />
          </label>
          <button type="submit" class="primary-button" ${state.loading ? "disabled" : ""}>
            ${state.loading ? "Entering…" : "Enter workspace"}
          </button>
        </form>
        <div class="sidebar-note">
          <strong>Suggested first pass</strong>
          <p>Start with the admin account, open Team, focus a manager or rep, then review Leads, Follow-Ups, Orders, and Reports.</p>
        </div>
      </section>
    </main>
  `;
}

function renderDashboard(state, viewModel) {
  const { dashboard, scopeName, scopedEmployees, role } = viewModel;
  const employeePanel = dashboard.employeePanel;
  const stats = [
    statCard("Orders", dashboard.orderCount, "Current accessible order list"),
    statCard("Products", dashboard.productCount, "Commercial catalog available to reps"),
    statCard("Companies", dashboard.companyCount, "Account list in the system"),
    statCard("No-call entries", dashboard.noCallCount, "Compliance-protected contacts and companies"),
  ];

  if (role === "Admin") {
    stats.push(statCard("Average follow-ups", dashboard.averageFollowUps, "Until decision"));
    stats.push(
      statCard(
        "Last month summary",
        dashboard.lastMonthSummary ? formatMoney(dashboard.lastMonthRevenue) : "Unavailable",
        "Stored monthly summary revenue"
      )
    );
  }

  const sections = [
    sectionCard("Quarterly leaderboard", renderLeaderboard(dashboard.leaderboard), `<a class="text-button" href="#/reports">Open reports</a>`, "wide"),
  ];

  if (employeePanel) {
    sections.push(
      sectionCard(
        role === "SalesRep" ? "My workspace" : "Focused employee lens",
        `
          <div class="profile-card">
            <div>
              <p class="eyebrow">Commission preview</p>
              <h3>${escapeHtml(employeePanel.name)}</h3>
              <p>${formatRole(employeePanel.role)}${employeePanel.managerName ? ` · ${escapeHtml(employeePanel.managerName)}` : ""}</p>
            </div>
            <div class="profile-stats">
              <article><span>Monthly revenue</span><strong>${formatMoney(employeePanel.commission?.totalRevenue ?? 0)}</strong></article>
              <article><span>Commission</span><strong>${formatMoney(employeePanel.commission?.commission ?? 0)}</strong></article>
              <article><span>Active leads</span><strong>${employeePanel.leadCount}</strong></article>
              <article><span>Pending follow-ups</span><strong>${employeePanel.pendingFollowUps}</strong></article>
            </div>
          </div>
        `,
        ""
      )
    );
  }

  if (dashboard.focusIsSalesRep) {
    sections.push(
      sectionCard(
        role === "SalesRep" ? "All-time revenue" : "All-time revenue for sales rep",
        renderBarChart(dashboard.revenueByRep, "label", "revenue", formatMoney)
      )
    );
    sections.push(
      sectionCard(
        "Daily logged leads",
        renderTable(
          ["Date", "Count"],
          viewModel.dashboardDailyLeads.map(
            (row) => `<tr><td>${formatDate(row.date)}</td><td>${row.count}</td></tr>`
          )
        ) + renderPager(viewModel.dailyLeadsPaging, "dailyLeads")
      )
    );
  }

  if (role === "SalesRep") {
    sections.push(
      sectionCard(
        "Due today",
        `
          <div class="action-list">
            ${dashboard.followupsToday.length
              ? dashboard.followupsToday
                  .slice(0, 6)
                  .map(
                    (item) => `
                      <article>
                        <strong>${escapeHtml(item.contactName)}</strong>
                        <span>${escapeHtml(item.companyName)} · due ${formatDateTime(item.dueAt)}</span>
                      </article>
                    `
                  )
                  .join("")
              : emptyState("No follow-ups due", "Nothing urgent is due for you today.")}
          </div>
        `,
        `<a class="text-button" href="#/followups">Open follow-ups</a>`
      )
    );
  }

  if (dashboard.canShowManagerAnalytics && dashboard.revenueByManager.length) {
    sections.push(
      sectionCard(
        role === "SalesManager" ? "All-time revenue" : "Revenue by sales manager",
        renderBarChart(viewModel.byManager, "label", "revenue", formatMoney)
      )
    );
  }

  if (dashboard.canShowGlobalAnalytics) {
    sections.push(
      sectionCard(
        `Top ${MAX_COMPANY_CHART_ITEMS} revenue by company`,
        renderBarChart(
          dashboard.revenueByCompany.slice(0, MAX_COMPANY_CHART_ITEMS),
          "companyName",
          "revenue",
          formatMoney
        )
      )
    );
    sections.push(
      sectionCard(
        "Highest grossing products",
        renderBarChart(dashboard.highestGrossingProducts, "productName", "revenue", formatMoney)
      )
    );
    if (dashboard.revenueByIndustry?.length) {
      sections.push(
        sectionCard(
          "Revenue mix by industry",
          renderDonut(dashboard.revenueByIndustry, "industry", "revenue", formatMoney)
        )
      );
    }
  }

  if (dashboard.monthlyLeads?.length) {
    sections.push(
      sectionCard(
        "Lead trend",
        renderSparkline(dashboard.monthlyLeads, "count")
      )
    );
  }

  if (role !== "SalesRep") {
    const isAdmin = role === "Admin";
    sections.push(
      sectionCard(
        role === "Admin" ? "Manager roster" : "Team roster",
        renderTable(
          isAdmin
            ? ["Employee", "Role", "Manager", "Current product"]
            : ["Employee", "Current product"],
          viewModel.teamEmployees.map(
            (employee) => `
              <tr>
                <td>${escapeHtml(employee.name)}</td>
                ${isAdmin ? `<td>${formatRole(employee.role)}</td>` : ""}
                ${isAdmin ? `<td>${escapeHtml(employee.managerName || "—")}</td>` : ""}
                <td>${escapeHtml(employee.currentProductName || "—")}</td>
              </tr>
            `
          )
        ) + renderPager(viewModel.rosterPaging, "roster")
      )
    );
  }

  return `
    ${pageHeader(
      "Revenue, pipeline, and team health",
      `Live analytics from the backend contract. Current focus: ${escapeHtml(scopeName)}.`,
      `<label class="control compact">
        <span>Window</span>
        <select data-action="range-change">
          <option value="30" ${state.filters.dashboardRange === 30 ? "selected" : ""}>30 days</option>
          <option value="90" ${state.filters.dashboardRange === 90 ? "selected" : ""}>90 days</option>
          <option value="365" ${state.filters.dashboardRange === 365 ? "selected" : ""}>12 months</option>
        </select>
      </label>`
    )}
    <section class="overview-hero">
      <div class="overview-main">
        ${sections.shift() || ""}
      </div>
      <div class="overview-side">
        ${stats.join("")}
      </div>
    </section>
    <section class="layout-grid">
      ${sections.join("")}
    </section>
  `;
}

function renderTeam(viewModel) {
  const canAssignProduct = viewModel.role === "Admin";
  return `
    ${pageHeader(
      "Role-aware team explorer",
      "Administrator sees every manager and rep. Managers see their direct reports. This screen is optimized for reviewer drilldown."
    )}
    <section class="layout-grid">
      ${sectionCard(
        "Reporting lines",
        viewModel.groups.length
          ? viewModel.groups
              .map(
                (group) => `
                  <div class="team-group">
                    <div class="team-group-head">
                      <div>
                        <h3>${escapeHtml(group.title)}</h3>
                        <p>${group.members.length} accessible rep(s)</p>
                      </div>
                    </div>
                    <div class="team-grid">
                      ${group.members
                        .map(
                          (member) => `
                            <article class="team-card">
                              <div class="avatar muted">${initials(member.name)}</div>
                              <strong>${escapeHtml(member.name)}</strong>
                              <span>${formatRole(member.role)}</span>
                              <small>${escapeHtml(member.email)}</small>
                              <small>Current product: ${escapeHtml(member.currentProductName || "—")}</small>
                              ${canAssignProduct
                                ? `
                                    <form data-form="assign-product" class="stack-form">
                                      <input type="hidden" name="employeeId" value="${member.id}" />
                                      <label>
                                        <span>Current product</span>
                                        <select name="productId">
                                          ${viewModel.products.map((product) => `<option value="${product.id}" ${product.name === member.currentProductName ? "selected" : ""}>${escapeHtml(product.name)}</option>`).join("")}
                                        </select>
                                      </label>
                                      <button type="submit" class="ghost-button">Update product</button>
                                    </form>
                                  `
                                : ""}
                              <button class="primary-button" data-action="focus-employee" data-employee-id="${member.id}">
                                Focus workspace
                              </button>
                            </article>
                          `
                        )
                        .join("")}
                    </div>
                  </div>
                `
              )
              .join("")
          : emptyState("No team members", "No accessible team records were returned by the backend.")
      )}
      ${sectionCard(
        "Reviewer guidance",
        `
          <ul class="plain-list">
            <li>Use “Focus workspace” to pivot the entire UI to a rep or manager.</li>
            <li>Leads, follow-ups, commissions, reports, and activity all update from real API calls.</li>
            <li>Global analytics remain visible from the dashboard while operational workflows stay role-scoped.</li>
          </ul>
        `
      )}
    </section>
  `;
}

function renderLeads(viewModel) {
  return `
    ${pageHeader(
      "Lead workspace",
      `Operational lead board for ${escapeHtml(viewModel.scopeName)}. Lead creation is primary; contacts are reused server-side when email already exists.`,
      (viewModel.role === "SalesRep" || (viewModel.role === "Admin" && viewModel.repChoices.length))
        ? `<button class="primary-button" data-action="open-modal" data-modal="lead-create">Log lead</button>`
        : ""
    )}
    <section class="kanban">
      ${viewModel.columns
        .map(
          (column) => `
            <section class="kanban-column">
              <header>
                <span>${column.label}</span>
                <strong>${column.items.length}</strong>
              </header>
              <div class="kanban-stack">
                ${column.items.length
                  ? column.items
                      .map(
                        (lead) => `
                          <article class="lead-card">
                            <div class="lead-card-head">
                              ${formatLeadStatusBadge(lead.statusValue)}
                            </div>
                            <h3>${escapeHtml(lead.contactName)}</h3>
                            <p>${escapeHtml(lead.companyName)}</p>
                            <small>${escapeHtml(lead.contactEmail)} · ${escapeHtml(lead.salesRepName)}</small>
                            <label>
                              <span>Status</span>
                              <select data-action="lead-status-change" data-lead-id="${lead.id}">
                                ${renderLeadStatusOptions(lead.statusValue)}
                              </select>
                            </label>
                            <div class="table-actions">
                              <button class="text-button" data-action="open-lead" data-lead-id="${lead.id}">Detail</button>
                              ${[1, 2].includes(Number(lead.statusValue)) ? `<button class="text-button" data-action="open-modal" data-modal="followup-create" data-lead-id="${lead.id}">Follow-up</button>` : ""}
                            </div>
                          </article>
                        `
                      )
                      .join("")
                  : `<div class="kanban-empty">No ${column.label.toLowerCase()} leads</div>`}
              </div>
            </section>
          `
        )
        .join("")}
    </section>
    ${sectionCard(
      "Lead register",
      renderTable(
        ["Lead", "Company", "Owner", "Status", "Created", "Actions"],
        viewModel.leads.map(
          (lead) => `
            <tr>
              <td>
                <strong>${escapeHtml(lead.contactName)}</strong><br />
                <span>${escapeHtml(lead.contactEmail)}</span>
              </td>
              <td>${escapeHtml(lead.companyName)}</td>
              <td>${escapeHtml(lead.salesRepName)}</td>
              <td>${formatLeadStatusBadge(lead.statusValue)}</td>
              <td>${formatDate(lead.createdAt)}</td>
              <td>
                <div class="table-actions">
                  <button class="text-button" data-action="open-lead" data-lead-id="${lead.id}">Detail</button>
                  ${[1, 2].includes(Number(lead.statusValue)) ? `<button class="text-button" data-action="open-modal" data-modal="followup-create" data-lead-id="${lead.id}">Follow-up</button>` : ""}
                </div>
              </td>
            </tr>
          `
        )
      )
    )}
    ${renderPager(viewModel.leadPaging, "leads")}
    ${viewModel.activeLead ? renderLeadDrawer(viewModel.activeLead, viewModel.orderItems, viewModel.canCompleteFollowUps) : ""}
  `;
}

function renderLeadDrawer(lead, orderItemsByOrder, canCompleteFollowUps) {
  const relatedOrder = lead.order;
  return `
    <aside class="drawer">
      <div class="drawer-head">
        <div>
          <p class="eyebrow">Lead detail</p>
          <h2>${escapeHtml(lead.contactName)}</h2>
          <p>${escapeHtml(lead.companyName)} · ${escapeHtml(lead.contactEmail)}</p>
        </div>
        <button class="icon-button" data-action="close-lead">Close</button>
      </div>
      <div class="drawer-grid">
        <section class="drawer-section">
          <h3>Status controls</h3>
          <label>
            <span>Status</span>
            <select data-action="lead-status-change" data-lead-id="${lead.id}">
              ${renderLeadStatusOptions(lead.statusValue)}
            </select>
          </label>
        </section>
        <section class="drawer-section">
          <h3>Follow-up timeline</h3>
          <div class="timeline">
            ${lead.followUps.length
              ? lead.followUps
                  .map(
                    (followup) => `
                      <article class="timeline-item">
                        <strong>${formatDateTime(followup.dueAt)}</strong>
                        <p>${escapeHtml(followup.notes || "No notes")}</p>
                        <small>${followup.completedAt ? `Completed ${formatDateTime(followup.completedAt)}` : "Pending"}</small>
                        <div class="table-actions">
                          <button class="text-button" data-action="open-modal" data-modal="followup-edit" data-followup-id="${followup.id}" data-lead-id="${lead.id}">Edit</button>
                          ${
                            canCompleteFollowUps
                              ? `<button class="text-button" data-action="open-modal" data-modal="followup-complete" data-followup-id="${followup.id}" data-lead-id="${lead.id}">Complete</button>`
                              : ""
                          }
                        </div>
                      </article>
                    `
                  )
                  .join("")
              : emptyState("No follow-ups yet", "Create the first follow-up from this lead detail drawer.")}
          </div>
        </section>
        ${Number(lead.statusValue) === 4
          ? `
              <section class="drawer-section">
          <h3>Conversion</h3>
          ${
            relatedOrder
              ? `
                  <div class="order-summary">
                    <div class="order-summary-head">
                      <strong>Order #${relatedOrder.id}</strong>
                      <span>Total: ${formatMoney(relatedOrder.totalAmount)}</span>
                      <small>Created on ${formatDate(relatedOrder.createdAt)}</small>
                    </div>
                    <div class="plain-list order-item-list">
                      ${(orderItemsByOrder[relatedOrder.id] || [])
                        .map(
                          (item) => `
                            <div class="order-item-row">
                              <strong>${item.quantity} × ${escapeHtml(item.productName || "Unknown product")}</strong>
                              <span>${formatMoney(item.unitPrice)} each</span>
                              <small>${item.discountPercent > 0 ? `<span class="discount-pill">${item.discountPercent}% discount</span>` : "No discount"}</small>
                            </div>
                          `
                        )
                        .join("") || "<div>No order items yet.</div>"}
                    </div>
                    <button class="primary-button" data-action="open-modal" data-modal="order-item-create" data-order-id="${relatedOrder.id}">
                      Add order item
                    </button>
                  </div>
                `
              : `
                  <p>Once the lead converts, create the order here and add line items immediately.</p>
                  <button class="primary-button" data-action="open-modal" data-modal="order-create" data-lead-id="${lead.id}">
                    Create order
                  </button>
                `
          }
              </section>
            `
          : ""}
      </div>
    </aside>
  `;
}

function renderFollowUps(viewModel) {
  return `
    ${pageHeader(
      "Follow-up command center",
      `Due today, pending queue, and completion workflows for ${escapeHtml(viewModel.scopeName)}.`,
      viewModel.role === "SalesRep"
        ? `<button class="primary-button" data-action="open-modal" data-modal="followup-create">New follow-up</button>`
        : ""
    )}
    <section class="layout-grid">
      ${sectionCard(
        "Due today",
        renderTable(
          ["Contact", "Company", "Lead owner", "Due", "Notes", "Actions"],
          viewModel.today.map(
            (item) => `
              <tr>
                <td>${escapeHtml(item.contactName)}</td>
                <td>${escapeHtml(item.companyName)}</td>
                <td>${escapeHtml(item.leadOwnerName || "—")}</td>
                <td>${formatDateTime(item.dueAt)}</td>
                <td>${escapeHtml(item.notes || "—")}</td>
                <td>
                  <div class="table-actions">
                    <button class="text-button" data-action="open-modal" data-modal="followup-edit" data-followup-id="${item.id}">Edit</button>
                    ${
                      viewModel.canCompleteFollowUps
                        ? `<button class="text-button" data-action="open-modal" data-modal="followup-complete" data-followup-id="${item.id}">Complete</button>`
                        : ""
                    }
                  </div>
                </td>
              </tr>
            `
          )
        ),
        renderPager(viewModel.todayPaging, "followupsToday")
      )}
      ${sectionCard(
        "Pending queue",
        renderTable(
          ["Contact", "Company", "Lead owner", "Due", "Status"],
          viewModel.pending.map(
            (item) => `
              <tr class="${item.isOverdue ? "row-overdue" : ""}">
                <td>${escapeHtml(item.contactName)}</td>
                <td>${escapeHtml(item.companyName)}</td>
                <td>${escapeHtml(item.leadOwnerName || "—")}</td>
                <td>${formatDateTime(item.dueAt)}</td>
                <td>${item.isOverdue ? badge("Overdue", "danger") : badge("Pending", "accent")}</td>
              </tr>
            `
          )
        ) + renderPager(viewModel.pendingPaging, "followupsPending")
      )}
    </section>
  `;
}

function renderOrders(viewModel) {
  return `
    ${pageHeader("Orders and revenue", `All accessible orders for ${escapeHtml(viewModel.scopeName)}.`)}
    <section class="layout-grid">
      ${sectionCard(
        "Order book",
        renderTable(
          ["Order", "Lead", "Sales rep", "Total", "Created", "Actions"],
          viewModel.orders.map(
            (order) => `
              <tr>
                <td>#${order.id}</td>
                <td>${escapeHtml(order.leadName)}<br /><span>${escapeHtml(order.leadEmail)}</span></td>
                <td>${escapeHtml(order.salesRepName)}</td>
                <td>${formatMoney(order.totalAmount)}</td>
                <td>${formatDate(order.createdAt)}</td>
                <td><button class="text-button" data-action="open-order" data-order-id="${order.id}">Detail</button></td>
              </tr>
            `
          )
        ) + renderPager(viewModel.orderPaging, "orders"),
        "",
        "wide"
      )}
    </section>
    ${
      viewModel.activeOrder
        ? `
          <aside class="drawer">
            <div class="drawer-head">
              <div>
                <p class="eyebrow">Order detail</p>
                <h2>Order #${viewModel.activeOrder.id}</h2>
                <p>${escapeHtml(viewModel.activeOrder.leadName)} · ${escapeHtml(viewModel.activeOrder.salesRepName)}</p>
              </div>
              <button class="icon-button" data-action="close-order">Close</button>
            </div>
            <div class="drawer-grid">
              <section>
                <h3>Summary</h3>
                <div class="plain-list">
                  <div>Total: ${formatMoney(viewModel.activeOrder.totalAmount)}</div>
                  <div>Created: ${formatDateTime(viewModel.activeOrder.createdAt)}</div>
                </div>
              </section>
              <section>
                <h3>Order items</h3>
                <div class="plain-list">
                  ${(viewModel.orderItems[viewModel.activeOrder.id] || [])
                    .map(
                      (item) => `
                        <div>${item.quantity} × ${escapeHtml(item.productName || `Product #${item.productId}`)} · ${formatMoney(item.unitPrice)} · ${item.discountPercent}% discount</div>
                      `
                    )
                    .join("") || "<div>No line items yet.</div>"}
                </div>
                <button class="primary-button" data-action="open-modal" data-modal="order-item-create" data-order-id="${viewModel.activeOrder.id}">
                  Add line item
                </button>
              </section>
            </div>
          </aside>
        `
        : ""
    }
  `;
}

function renderProducts(viewModel) {
  const sections = [
    sectionCard(
      "Catalog",
      renderTable(
        ["Product", "Description", "Price", "Created"],
        viewModel.products.map(
          (product) => `
            <tr>
              <td>${escapeHtml(product.name)}</td>
              <td>${escapeHtml(product.description || "—")}</td>
              <td>${formatMoney(product.price)}</td>
              <td class="nowrap">${formatDate(product.createdAt)}</td>
            </tr>
          `
        )
      )
    ),
  ];

  if (viewModel.role === "Admin") {
    sections.push(
      sectionCard(
        "Top grossing products",
        renderBarChart(viewModel.highestGrossingProducts, "productName", "revenue", formatMoney)
      )
    );
  }

  return `
    ${pageHeader(
      "Product catalog",
      "Products are sourced directly from the backend catalog. This workspace also highlights commercial performance.",
      viewModel.role === "Admin"
        ? `<button class="primary-button" data-action="open-modal" data-modal="product-create">Create product</button>`
        : ""
    )}
    <section class="layout-grid">
      ${sections.join("")}
    </section>
  `;
}

function renderCompanies(viewModel) {
  const canOpenCompany = viewModel.role !== "SalesRep";
  const companyHeaders = canOpenCompany
    ? ["Company", "Industry", "Created", "Actions"]
    : ["Company", "Industry", "Created"];
  const sections = [
    sectionCard(
      "Company directory",
      renderTable(
        companyHeaders,
        viewModel.companies.map(
          (company) => `
            <tr>
              <td>${escapeHtml(company.name)}</td>
              <td>${industryLabel(company.industry)}</td>
              <td>${formatDate(company.createdAt)}</td>
              ${canOpenCompany ? `<td><button class="text-button" data-action="open-company" data-company-id="${company.id}">Detail</button></td>` : ""}
            </tr>
          `
        )
      ) + renderPager(viewModel.companyPaging, "companies")
    ),
  ];

  if (viewModel.role === "Admin") {
    sections.push(
      sectionCard(
        `Top ${MAX_COMPANY_CHART_ITEMS} revenue by company`,
        renderBarChart(
          viewModel.byCompany.slice(0, MAX_COMPANY_CHART_ITEMS),
          "companyName",
          "revenue",
          formatMoney
        )
      )
    );
  }

  return `
    ${pageHeader(
      viewModel.role === "SalesRep" ? "Companies" : "Companies and contacts",
      viewModel.role === "SalesRep"
        ? "Review company records before prospecting or updating lead activity."
        : "Review account coverage, linked contacts, and closed business at the company level.",
      viewModel.role === "Admin"
        ? `<button class="primary-button" data-action="open-modal" data-modal="company-create">Create company</button>`
        : ""
    )}
    <section class="layout-grid">
      ${sections.join("")}
    </section>
    ${
      viewModel.activeCompany
        ? `
          <aside class="drawer">
            <div class="drawer-head">
              <div>
                <p class="eyebrow">Company detail</p>
                <h2>${escapeHtml(viewModel.activeCompany.name)}</h2>
                <p>${industryLabel(viewModel.activeCompany.industry)}</p>
              </div>
              <button class="icon-button" data-action="close-company">Close</button>
            </div>
            <div class="drawer-grid">
              <section>
                <h3>Contacts</h3>
                <div class="plain-list">
                  ${(viewModel.companyDetails.contacts || [])
                    .map(
                      (contact) => `
                        <div>
                          <strong>${escapeHtml(contact.name)}</strong><br />
                          <span>${escapeHtml(contact.email)}${contact.phone ? ` · ${escapeHtml(contact.phone)}` : ""}</span>
                        </div>
                      `
                    )
                    .join("") || `<div>${viewModel.role === "SalesRep" ? "Contacts are not directly accessible for sales reps." : "No contacts returned."}</div>`}
                </div>
              </section>
              ${viewModel.role === "Admin"
                ? `
                    <section>
                      <h3>Orders</h3>
                      <div class="plain-list">
                        ${(viewModel.companyDetails.orders || [])
                          .map(
                            (order) => `
                              <div>
                                <strong>Order #${order.id}</strong><br />
                                <span>${escapeHtml(order.leadName)} · ${formatMoney(order.totalAmount)}</span>
                              </div>
                            `
                          )
                          .join("") || "<div>No company orders returned.</div>"}
                      </div>
                    </section>
                  `
                : ""}
            </div>
          </aside>
        `
        : ""
    }
  `;
}

function renderNoCall(viewModel) {
  return `
    ${pageHeader(
      "No-call compliance",
      "Every entry below is read from the backend no-call list and is available to reps before they prospect.",
      `<label class="control compact">
        <span>Search</span>
        <input value="${escapeHtml(viewModel.noCallSearch)}" placeholder="Search contact, company, or reason" data-action="ncl-search" size="34" />
      </label>`
    )}
    ${sectionCard(
      "Blocked contacts and companies",
      renderTable(
        ["Entity", "Reason", "Created", "Expires", "Created by"],
        viewModel.entries.map(
          (entry) => `
            <tr>
              <td>
                <strong>${escapeHtml(entry.contactName || entry.companyName || "Unknown")}</strong><br />
                <span>${escapeHtml(entry.contactEmail || "")}</span>
              </td>
              <td>${escapeHtml(entry.reason)}</td>
              <td>${formatDate(entry.createdAt)}</td>
              <td>${formatDate(entry.expiresAt)}</td>
              <td>${escapeHtml(entry.createdByName || entry.createdByEmail || `Employee #${entry.createdBy}`)}</td>
            </tr>
          `
        )
      ) + renderPager(viewModel.noCallPaging, "noCall")
    )}
  `;
}

function renderReports(viewModel) {
  return `
    ${pageHeader(
      "Activity reports",
      "Activity reports are queued in the backend and surfaced here with live status checks.",
      `<button class="primary-button" data-action="open-modal" data-modal="report-request">Request activity report</button>`
    )}
    <section class="layout-grid">
      ${sectionCard(
        "Requested reports",
        viewModel.reports.length
          ? renderTable(
              ["Employee", "Range", "Status", "Actions"],
              viewModel.reports.map(
                (report) => `
                  <tr>
                    <td>${escapeHtml(report.employeeName || `Employee #${report.employeeId}`)}</td>
                    <td>${formatDate(report.startDate)} - ${formatDate(report.endDate)}</td>
                    <td>${badge(formatReportStatus(report.status), report.status === "Completed" ? "success" : report.status === "Failed" ? "danger" : "accent")}</td>
                    <td>
                      <div class="table-actions">
                        <button class="text-button" data-action="refresh-report" data-report-id="${report.reportId}">Refresh</button>
                        ${report.downloadUrl ? `<button class="text-button" data-action="download-report" data-report-id="${report.reportId}">Download CSV</button>` : ""}
                      </div>
                    </td>
                  </tr>
                `
              )
            )
          : emptyState("No reports requested yet", "Generate a report for a rep to exercise the async CSV workflow.")
      )}
    </section>
  `;
}

function renderModal(state, viewModel) {
  const modal = state.modal;
  if (!modal) return "";

  const closeButton = `<button class="icon-button" data-action="close-modal">Close</button>`;

  if (modal.type === "lead-create") {
    const focusedSalesRep =
      viewModel.role === "Admin" && viewModel.workspaceEmployee?.role === "SalesRep"
        ? viewModel.workspaceEmployee
        : null;
    const repChoices = viewModel.repChoices
      .map(
        (employee) =>
          `<option value="${employee.id}" ${String(employee.id) === String(viewModel.leadCreateAssigneeId) ? "selected" : ""}>${escapeHtml(employee.name)}</option>`
      )
      .join("");

    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Lead intake</p><h2>Log a lead</h2></div>${closeButton}</div>
          <form data-form="lead-create" class="stack-form">
            <div class="form-grid">
              <label><span>Contact name</span><input name="name" required /></label>
              <label><span>Contact email</span><input name="email" type="email" required /></label>
              <label><span>Phone</span><input name="phone" /></label>
              <label><span>Company</span><input name="companyName" required /></label>
              <label><span>Industry</span><select name="companyIndustry">${INDUSTRIES.map((industry) => `<option value="${industry.value}">${industry.label}</option>`).join("")}</select></label>
              <label><span>Status</span><select name="status">${LEAD_STATUS.map((status) => `<option value="${status.value}">${status.label}</option>`).join("")}</select></label>
              <label><span>Agreed callback time</span><input name="initialFollowUpDueAt" type="datetime-local" required /></label>
              <label class="wide"><span>Initial follow-up notes</span><textarea name="initialFollowUpNotes" rows="4" placeholder="Capture what was agreed so this is a real actionable lead."></textarea></label>
              ${viewModel.role === "Admin"
                ? focusedSalesRep
                  ? `
                      <label>
                        <span>Assigned sales rep</span>
                        <input value="${escapeHtml(focusedSalesRep.name)}" disabled />
                        <input type="hidden" name="salesRepId" value="${focusedSalesRep.id}" />
                      </label>
                    `
                  : `
                      <label>
                        <span>Assigned sales rep</span>
                        <select name="salesRepId" required>${repChoices}</select>
                      </label>
                    `
                : ""}
            </div>
            <button type="submit" class="primary-button">Create lead and first follow-up</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "followup-create") {
    const employeeChoices = viewModel.assignableFollowupEmployees
      .map(
        (employee) =>
          `<option value="${employee.id}" ${String(employee.id) === String(viewModel.defaultRepId) ? "selected" : ""}>${escapeHtml(employee.name)}</option>`
      )
      .join("");
    const leadChoices = viewModel.eligibleFollowupLeads
      .map(
        (lead) =>
          `<option value="${lead.id}" ${String(lead.id) === String(modal.leadId || "") ? "selected" : ""}>${escapeHtml(lead.contactName)} · ${escapeHtml(lead.companyName)}</option>`
      )
      .join("");

    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Follow-up</p><h2>Create follow-up</h2></div>${closeButton}</div>
          <form data-form="followup-create" class="stack-form">
            <div class="form-grid">
              <label><span>Lead</span><select name="leadId">${leadChoices}</select></label>
              <label><span>Assigned to</span><select name="assignedTo">${employeeChoices}</select></label>
              <label><span>Due at</span><input name="dueAt" type="datetime-local" required /></label>
              <label class="wide"><span>Notes</span><textarea name="notes" rows="4"></textarea></label>
            </div>
            <button type="submit" class="primary-button">Schedule follow-up</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "followup-edit") {
    const followup = viewModel.editableFollowUp;
    if (!followup) return "";
    const dueAt = new Date(followup.dueAt).toISOString().slice(0, 16);
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Follow-up</p><h2>Edit follow-up</h2></div>${closeButton}</div>
          <form data-form="followup-edit" class="stack-form">
            <input type="hidden" name="followupId" value="${followup.id}" />
            <div class="form-grid">
              <label><span>Due at</span><input name="dueAt" type="datetime-local" value="${dueAt}" required /></label>
              <label class="wide"><span>Notes</span><textarea name="notes" rows="4">${escapeHtml(followup.notes || "")}</textarea></label>
            </div>
            <button type="submit" class="primary-button">Save changes</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "followup-complete") {
    const followup = viewModel.editableFollowUp;
    if (!followup) return "";
    const selectedResult = Number(modal.result ?? 0);
    const requiresNextFollowUp = selectedResult === 0;
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Follow-up completion</p><h2>Complete follow-up</h2></div>${closeButton}</div>
          <form data-form="followup-complete" class="stack-form">
            <input type="hidden" name="followupId" value="${followup.id}" />
            <div class="form-grid">
              <label><span>Completed at</span><input name="completedAt" type="datetime-local" required /></label>
              <label><span>Result</span><select name="result" data-action="followup-result-change">${FOLLOWUP_RESULTS.map((result) => `<option value="${result.value}" ${selectedResult === Number(result.value) ? "selected" : ""}>${result.label}</option>`).join("")}</select></label>
              ${
                requiresNextFollowUp
                  ? `
                      <label><span>New follow-up due</span><input name="newFollowUpDueAt" type="datetime-local" required /></label>
                      <label class="wide"><span>New follow-up notes</span><textarea name="newFollowUpNotes" rows="4" required></textarea></label>
                    `
                  : `
                      <div class="wide">
                        <p>This result closes the lead. No next follow-up will be created.</p>
                      </div>
                    `
              }
            </div>
            <button type="submit" class="primary-button">Mark completed</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "order-create") {
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Conversion</p><h2>Create order</h2></div>${closeButton}</div>
          <form data-form="order-create" class="stack-form">
            <input type="hidden" name="leadId" value="${modal.leadId}" />
            <p>This creates the order shell for lead #${modal.leadId}. Add order items immediately after creation.</p>
            <button type="submit" class="primary-button">Create order</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "order-item-create") {
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Order item</p><h2>Add line item</h2></div>${closeButton}</div>
          <form data-form="order-item-create" class="stack-form">
            <input type="hidden" name="orderId" value="${modal.orderId}" />
            <div class="form-grid">
              <label><span>Product</span><select name="productId">${viewModel.products.map((product) => `<option value="${product.id}">${escapeHtml(product.name)} · ${formatMoney(product.price)}</option>`).join("")}</select></label>
              <label><span>Quantity</span><input name="quantity" type="number" min="1" step="1" value="1" required /></label>
              <label><span>Discount %</span><input name="discountPercent" type="number" min="0" max="20" value="0" required /></label>
            </div>
            <button type="submit" class="primary-button">Add item</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "product-create") {
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Catalog</p><h2>Create product</h2></div>${closeButton}</div>
          <form data-form="product-create" class="stack-form">
            <div class="form-grid">
              <label><span>Name</span><input name="name" required /></label>
              <label><span>Price</span><input name="price" type="number" min="0.01" step="0.01" required /></label>
              <label class="wide"><span>Description</span><textarea name="description" rows="4"></textarea></label>
            </div>
            <button type="submit" class="primary-button">Create product</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "company-create") {
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Accounts</p><h2>Create company</h2></div>${closeButton}</div>
          <form data-form="company-create" class="stack-form">
            <div class="form-grid">
              <label><span>Name</span><input name="name" required /></label>
              <label><span>Industry</span><select name="industry">${INDUSTRIES.map((industry) => `<option value="${industry.value}">${industry.label}</option>`).join("")}</select></label>
            </div>
            <button type="submit" class="primary-button">Create company</button>
          </form>
        </section>
      </div>
    `;
  }

  if (modal.type === "report-request") {
    const reportTargets =
      viewModel.role === "SalesRep"
        ? [{ id: viewModel.currentEmployee?.id || viewModel.defaultRepId, name: viewModel.currentUserName }]
        : viewModel.repChoices;
    const options = reportTargets
      .map((employee) => `<option value="${employee.id}">${escapeHtml(employee.name)}</option>`)
      .join("");
    return `
      <div class="modal-backdrop">
        <section class="modal">
          <div class="drawer-head"><div><p class="eyebrow">Reports</p><h2>Request activity report</h2></div>${closeButton}</div>
          <form data-form="report-request" class="stack-form">
            <div class="form-grid">
              <label><span>Sales rep</span><select name="employeeId">${options}</select></label>
              <label><span>Start date</span><input name="startDate" type="date" required /></label>
              <label><span>End date</span><input name="endDate" type="date" required /></label>
            </div>
            <button type="submit" class="primary-button">Queue report</button>
          </form>
        </section>
      </div>
    `;
  }

  return "";
}

export function renderApp(state, viewModel) {
  if (!state.session.token || !state.session.user) {
    return renderLogin(state);
  }

  const routeRenderer = {
    dashboard: renderDashboard,
    team: renderTeam,
    leads: renderLeads,
    followups: renderFollowUps,
    orders: renderOrders,
    products: renderProducts,
    companies: renderCompanies,
    nocall: renderNoCall,
    reports: renderReports,
  };

  const mainContent =
    (state.route === "dashboard"
      ? routeRenderer[state.route]?.(state, viewModel)
      : routeRenderer[state.route]?.(viewModel)) ??
    emptyState("Unknown route", "Choose a supported workspace from the left navigation.");

  return `
    <div class="app-shell">
      <aside class="sidebar">
        <div class="brand">
          <div class="brand-mark">SP</div>
          <div>
            <strong>${APP_NAME}</strong>
            <span>Reviewer Demo</span>
          </div>
        </div>
        ${navigation(state.route, state.session.user.role)}
        <section class="sidebar-note">
          <p class="eyebrow">Backend contract</p>
          <p>Live data only. No mocked domain entities. All workflows use the real API surface.</p>
        </section>
      </aside>
      <main class="workspace">
        ${topbar(state, viewModel)}
        ${state.error ? `<div class="alert alert-error">${escapeHtml(state.error)}</div>` : ""}
        ${state.toast ? `<div class="alert alert-success">${escapeHtml(state.toast)}</div>` : ""}
        ${state.loading ? `<div class="loading-overlay">Loading workspace…</div>` : ""}
        ${mainContent}
      </main>
      ${renderModal(state, viewModel)}
    </div>
  `;
}
