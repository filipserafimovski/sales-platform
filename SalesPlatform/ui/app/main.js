import { api } from "./api.js";
import { ROUTES } from "./constants.js";
import { renderApp } from "./views.js";
import { clearSession, loadSession, persistSession, resetWorkspaceFilters, state } from "./state.js";
import {
  decodeJwt,
  daysAgo,
  normalizeRole,
  toIsoEndOfDay,
  toIsoStartOfDay,
  todayIsoLocal,
  uniqueBy,
} from "./utils.js";

const app = document.querySelector("#app");
let toastTimeoutId = null;
let errorTimeoutId = null;
const PAGE_SIZES = {
  dailyLeads: 10,
  roster: 8,
  leads: 16,
  followupsToday: 8,
  followupsPending: 8,
  orders: 12,
  companies: 12,
  noCall: 12,
};

loadSession();
if (state.session.token) {
  api.setToken(state.session.token);
}

function setRouteFromHash() {
  const hash = window.location.hash.replace(/^#\//, "") || "dashboard";
  state.route = ROUTES.includes(hash) ? hash : "dashboard";
}

function navigate(route) {
  window.location.hash = `#/${route}`;
}

function setLoading(isLoading) {
  state.loading = isLoading;
  render();
}

function toast(message) {
  state.toast = message;

  if (toastTimeoutId) {
    clearTimeout(toastTimeoutId);
  }

  toastTimeoutId = setTimeout(() => {
    state.toast = "";
    render();
  }, 2500);
}

function resetError() {
  state.error = "";

  if (errorTimeoutId) {
    clearTimeout(errorTimeoutId);
    errorTimeoutId = null;
  }
}

function setError(error) {
  state.error = error instanceof Error ? error.message : String(error);

  if (errorTimeoutId) {
    clearTimeout(errorTimeoutId);
  }

  errorTimeoutId = setTimeout(() => {
    state.error = "";
    render();
  }, 6000);
}

function currentUser() {
  return state.session.user;
}

function currentUserRole() {
  return normalizeRole(currentUser()?.role);
}

function normalizeEmployee(employee) {
  if (!employee) return employee;
  return {
    ...employee,
    role: normalizeRole(employee.role),
  };
}

function accessibleEmployees() {
  if (!currentUser()) return [];

  const allEmployees = (state.data.employees || []).map(normalizeEmployee);

  if (currentUserRole() === "SalesRep") {
    return [];
  }

  return allEmployees;
}

function accessibleSalesReps() {
  if (currentUserRole() === "SalesRep") {
    return [
      {
        id: currentUser().employeeId,
        name: state.session.displayName || `Employee #${currentUser().employeeId}`,
        role: "SalesRep",
      },
    ];
  }

  return accessibleEmployees().filter((employee) => employee.role === "SalesRep");
}

function employeeMap() {
  return Object.fromEntries(
    (state.data.employees || []).map((employee) => {
      const normalizedEmployee = normalizeEmployee(employee);
      return [normalizedEmployee.id, normalizedEmployee];
    })
  );
}

function currentEmployeeRecord() {
  const user = currentUser();
  if (!user) return null;
  return state.data.me || employeeMap()[user.employeeId] || null;
}

function syncDisplayNameFallback() {
  if (currentEmployeeRecord()?.name) {
    state.session.displayName = currentEmployeeRecord().name;
    persistSession();
    return;
  }

  if (currentUserRole() !== "SalesRep") {
    return;
  }

  const inferredName =
    state.data.orders.find((order) => order.salesRepName)?.salesRepName ||
    state.data.leads.find((lead) => lead.salesRepName)?.salesRepName ||
    null;

  if (inferredName) {
    state.session.displayName = inferredName;
    persistSession();
  }
}

function findEmployeeNameById(employeeId) {
  if (employeeId === currentUser()?.employeeId && state.data.me?.name) {
    return state.data.me.name;
  }

  const direct = employeeMap()[employeeId]?.name;
  if (direct) return direct;

  if (employeeId === currentUser()?.employeeId && state.session.displayName) {
    return state.session.displayName;
  }

  return state.data.orders.find((order) => order.salesRepId === employeeId)?.salesRepName || null;
}

function teamEmployeeMap() {
  return Object.fromEntries((state.data.myTeam || []).map((employee) => [employee.id, employee]));
}

function visibleEmployeeName(employeeId) {
  return (
    employeeMap()[employeeId]?.name ||
    teamEmployeeMap()[employeeId]?.name ||
    findEmployeeNameById(employeeId) ||
    `Employee #${employeeId}`
  );
}

function workspaceEmployeeRecord() {
  const scopedId = state.filters.workspaceEmployeeId;
  if (!scopedId) {
    return currentEmployeeRecord();
  }

  return employeeMap()[scopedId] || null;
}

function analyticsEmployeeId() {
  if (currentUserRole() === "SalesRep") {
    return currentUser()?.employeeId || null;
  }

  const employee = workspaceEmployeeRecord();
  if (employee?.role === "SalesRep") {
    return employee.id;
  }

  return null;
}

async function optionalRequest(requestFactory, fallback, options = {}) {
  const { allowStatuses = [403, 404], allowMessages = [] } = options;

  try {
    return await requestFactory();
  } catch (error) {
    const message = error instanceof Error ? error.message : String(error);
    const status = Number(error?.status || message.match(/\((\d{3})\)/)?.[1]);
    if (allowStatuses.includes(status) || allowMessages.some((item) => message.includes(item))) {
      return fallback;
    }

    throw error;
  }
}

function compareByDateDesc(left, right, field = "createdAt") {
  return new Date(right?.[field] || 0).getTime() - new Date(left?.[field] || 0).getTime();
}

function compareByDueDateAsc(left, right) {
  return new Date(left?.dueAt || 0).getTime() - new Date(right?.dueAt || 0).getTime();
}

function toLocalDateKey(value) {
  const date = new Date(value);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function dueToday(items) {
  const today = todayIsoLocal();
  return items.filter((item) => toLocalDateKey(item.dueAt) === today);
}

function paginate(items, key) {
  const pageSize = PAGE_SIZES[key];
  const totalPages = Math.max(1, Math.ceil(items.length / pageSize));
  const currentPage = Math.min(state.filters.pages[key] || 1, totalPages);
  state.filters.pages[key] = currentPage;
  const start = (currentPage - 1) * pageSize;

  return {
    items: items.slice(start, start + pageSize),
    currentPage,
    totalPages,
    totalItems: items.length,
  };
}

function resetWorkspacePages() {
  Object.assign(state.filters.pages, {
    dailyLeads: 1,
    roster: 1,
    leads: 1,
    followupsToday: 1,
    followupsPending: 1,
    orders: 1,
    companies: 1,
    noCall: 1,
  });
}

function downloadBlob(blob, fileName) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 0);
}

function scopeEmployeeId() {
  if (currentUserRole() === "SalesRep") {
    return currentUser().employeeId;
  }

  return state.filters.workspaceEmployeeId;
}

function sanitizeWorkspaceScope() {
  const role = currentUserRole();

  if (role === "SalesRep") {
    state.filters.workspaceEmployeeId = null;
    return;
  }

  const allowedEmployeeIds = new Set(
    (role === "Admin"
      ? accessibleEmployees().filter(
          (employee) => employee.role === "SalesRep" || employee.role === "SalesManager"
        )
      : accessibleSalesReps()
    ).map((employee) => Number(employee.id))
  );

  if (!allowedEmployeeIds.has(Number(state.filters.workspaceEmployeeId))) {
    state.filters.workspaceEmployeeId = null;
  }
}

async function login(email, password) {
  setLoading(true);
  resetError();

  try {
    const result = await api.login(email, password);
    const token = result?.token || result?.accessToken || result?.jwt;
    if (!token) {
      throw new Error("Login succeeded but the API did not return a token.");
    }

    const user = decodeJwt(token);

    state.session.token = token;
    state.session.user = user;
    state.session.displayName = `Employee #${user.employeeId}`;
    resetWorkspaceFilters();
    api.setToken(token);
    persistSession();

    await bootstrap();
    setRouteFromHash();
    if (!window.location.hash) {
      navigate("dashboard");
      state.route = "dashboard";
    }
    await loadRouteData();
  } catch (error) {
    clearSession();
    api.setToken(null);
    setError(error);
  } finally {
    setLoading(false);
    render();
  }
}

async function bootstrap() {
  const user = currentUser();
  if (!user) return;
  const role = currentUserRole();

  const employeesRequest =
    role === "Admin" || role === "SalesManager" ? api.getEmployees() : Promise.resolve([]);

  const sharedRequests = [
    employeesRequest,
    optionalRequest(() => api.getMe(), null),
    optionalRequest(() => api.getMyTeam(), []),
    api.getProducts(),
    api.getCompanies(),
    api.getOrders(),
    api.getNoCallList(),
    optionalRequest(() => api.getQuarterlyLeaderboard(), []),
    optionalRequest(() => api.getActivityReports(), []),
  ];

  const [employees, me, myTeam, products, companies, orders, noCallList, leaderboard, reports] =
    await Promise.all(sharedRequests);

  state.data.me = me ? normalizeEmployee(me) : null;
  state.data.myTeam = (myTeam || []).map(normalizeEmployee);
  state.data.employees = employees.map(normalizeEmployee);
  state.data.products = products;
  state.data.companies = companies;
  state.data.orders = orders;
  state.data.noCallList = noCallList;
  state.data.reports = Object.fromEntries((reports || []).map((report) => [report.reportId, report]));
  state.data.dashboard = {
    leaderboard,
  };

  const selfRecord =
    state.data.me || state.data.employees.find((employee) => employee.id === user.employeeId);
  if (selfRecord?.name) {
    state.session.displayName = selfRecord.name;
    persistSession();
  } else if (!state.session.displayName?.startsWith("Employee #")) {
    state.session.displayName = `Employee #${user.employeeId}`;
  }

  syncDisplayNameFallback();

  sanitizeWorkspaceScope();
}

async function loadDashboardData() {
  const user = currentUser();
  const role = currentUserRole();
  const scopedEmployee = workspaceEmployeeRecord();
  const range = state.filters.dashboardRange;
  const startDate = daysAgo(range);
  const endDate = new Date().toISOString();
  const query = `?startDate=${encodeURIComponent(startDate)}&endDate=${encodeURIComponent(endDate)}`;

  const analyticsId = analyticsEmployeeId();
  const employeeQuery = analyticsId ? `${query}&salesRepId=${analyticsId}` : query;

  const requests = [
    role === "Admin"
      ? optionalRequest(() => api.getHighestGrossingProducts(query), [])
      : Promise.resolve([]),
    role === "Admin"
      ? optionalRequest(() => api.getRevenueBySalesRep(analyticsId ? employeeQuery : query), [])
      : analyticsId
        ? optionalRequest(() => api.getRevenueBySalesRep(employeeQuery), [])
        : Promise.resolve([]),
    role === "Admin"
      ? optionalRequest(() => api.getRevenueBySalesManager(query), [])
      : role === "SalesManager"
        ? optionalRequest(
            () => api.getRevenueBySalesManager(`${query}&managerId=${user.employeeId}`),
            []
          )
        : Promise.resolve([]),
    role === "Admin" ? optionalRequest(() => api.getRevenueByCompany(query), []) : Promise.resolve([]),
    role === "Admin" ? optionalRequest(() => api.getRevenueByIndustry(query), []) : Promise.resolve([]),
    role === "Admin"
      ? optionalRequest(() => api.getDailyLoggedLeads(analyticsId ? employeeQuery : query), [])
      : analyticsId
        ? optionalRequest(() => api.getDailyLoggedLeads(employeeQuery), [])
        : Promise.resolve([]),
    role === "Admin"
      ? optionalRequest(() => api.getMonthlyLoggedLeads(analyticsId ? employeeQuery : query), [])
      : analyticsId
        ? optionalRequest(() => api.getMonthlyLoggedLeads(employeeQuery), [])
        : Promise.resolve([]),
    role === "Admin"
      ? optionalRequest(() => api.getAverageFollowUpsUntilDecision(), null)
      : Promise.resolve(null),
    role === "Admin"
      ? optionalRequest(() => api.getLastMonthSummary(), null, {
          allowStatuses: [400, 403, 404, 409, 500],
          allowMessages: ["Monthly summary"],
        })
      : Promise.resolve(null),
    optionalRequest(() => api.getQuarterlyLeaderboard(), []),
  ];

  const [
    highestGrossingProducts,
    revenueByRep,
    revenueByManager,
    revenueByCompany,
    revenueByIndustry,
    dailyLeads,
    monthlyLeads,
    averageFollowUps,
    lastMonthSummary,
    leaderboard,
  ] = await Promise.all(requests);

  let focusedEmployeePanel = null;
  let focusedPendingFollowUps = [];
  const focusedEmployeeId = role === "SalesRep" ? user.employeeId : scopeEmployeeId();
  if (focusedEmployeeId) {
    const [commission, leads, pending] = await Promise.all([
      optionalRequest(() => api.getCommissionPreview(focusedEmployeeId), null),
      optionalRequest(() => api.getLeadsBySalesRep(focusedEmployeeId), []),
      optionalRequest(() => api.getPendingFollowUps(focusedEmployeeId), []),
    ]);
    focusedPendingFollowUps = [...pending].sort(compareByDueDateAsc);

    const employee = employeeMap()[focusedEmployeeId] || {
      name:
        focusedEmployeeId === user.employeeId
          ? state.session.displayName || `Employee #${focusedEmployeeId}`
          : `Employee #${focusedEmployeeId}`,
      role: focusedEmployeeId === user.employeeId ? currentUserRole() : "SalesRep",
      managerName: "",
    };

    focusedEmployeePanel = {
      ...employee,
      commission,
      leadCount: leads.filter((lead) => !["Lost", "Won"].includes(lead.status)).length,
      pendingFollowUps: focusedPendingFollowUps.length,
    };
  }

  state.data.dashboard = {
    leaderboard,
    highestGrossingProducts,
    revenueByRep: revenueByRep.map((row) => ({
      ...row,
      label: findEmployeeNameById(row.salesRepId) || `Rep #${row.salesRepId}`,
    })),
    revenueByManager: revenueByManager.map((row) => ({
      ...row,
      label: findEmployeeNameById(row.salesManagerId) || `Manager #${row.salesManagerId}`,
    })),
    revenueByCompany,
    revenueByIndustry,
    dailyLeads,
    monthlyLeads,
    averageFollowUps: averageFollowUps == null ? "—" : Number(averageFollowUps).toFixed(1),
    lastMonthSummary,
    followupsToday: role === "SalesRep" ? dueToday(focusedPendingFollowUps) : [],
    employeePanel: focusedEmployeePanel,
    orderCount: state.data.orders.length,
    productCount: state.data.products.length,
    companyCount: state.data.companies.length,
    noCallCount: state.data.noCallList.length,
    lastMonthRevenue: (lastMonthSummary?.revenueByCompany || []).reduce(
      (sum, row) => sum + Number(row.revenue || 0),
      0
    ),
    canShowGlobalAnalytics: role === "Admin",
    canShowManagerAnalytics: role === "Admin" || role === "SalesManager",
    focusIsSalesRep: scopedEmployee?.role === "SalesRep" || role === "SalesRep",
  };
}

async function loadLeadWorkspace() {
  const scopedId = scopeEmployeeId();
  const reps =
    currentUserRole() === "SalesRep"
      ? [{ id: currentUser().employeeId }]
      : scopedId
        ? [{ id: scopedId }]
        : accessibleSalesReps();
  const leadLists = await Promise.all(reps.map((rep) => api.getLeadsBySalesRep(rep.id)));
  const leads = uniqueBy(leadLists.flat(), (lead) => lead.id)
    .map((lead) => ({
      ...lead,
      statusValue: { Contacted: 1, Qualified: 2, Lost: 3, Won: 4 }[lead.status] || lead.status,
    }))
    .sort((left, right) => compareByDateDesc(left, right, "createdAt"));
  state.data.leads = leads;
  syncDisplayNameFallback();
}

async function loadFollowUpWorkspace() {
  const scopedId = scopeEmployeeId();
  const pending = scopedId ? await api.getPendingFollowUps(scopedId) : [];
  const sortedPending = [...pending].sort(compareByDueDateAsc);
  state.data.followupsToday = dueToday(sortedPending);
  state.data.pendingFollowups = sortedPending;
}

async function ensureLeadDetail(leadId) {
  const key = String(leadId);
  if (state.data.leadDetails[key]) {
    return;
  }

  const [lead, followUps] = await Promise.all([api.getLeadById(leadId), api.getFollowUpsByLead(leadId)]);
  const order = state.data.orders.find((item) => item.leadName === lead.contactName && item.leadEmail === lead.contactEmail) || null;

  state.data.leadDetails[key] = {
    ...lead,
    statusValue: { Contacted: 1, Qualified: 2, Lost: 3, Won: 4 }[lead.status] || lead.status,
    followUps,
    order,
  };

  if (order && !state.data.orderItems[order.id]) {
    state.data.orderItems[order.id] = await api.getOrderItemsByOrder(order.id);
  }
}

async function ensureOrderDetail(orderId) {
  if (!state.data.orderItems[orderId]) {
    state.data.orderItems[orderId] = await api.getOrderItemsByOrder(orderId);
  }
}

async function ensureCompanyDetail(companyId) {
  const key = String(companyId);
  if (state.data.companyDetails[key]) {
    return;
  }

  const role = currentUserRole();
  const [contacts, orders] = await Promise.all([
    role === "SalesRep" ? Promise.resolve([]) : optionalRequest(() => api.getContactsByCompany(companyId), []),
    role === "Admin" ? optionalRequest(() => api.get(`/Orders/company/${companyId}`), []) : Promise.resolve([]),
  ]);

  state.data.companyDetails[key] = { contacts, orders };
}

async function loadRouteData() {
  if (!currentUser()) return;

  switch (state.route) {
    case "dashboard":
      await loadDashboardData();
      break;
    case "team":
      break;
    case "leads":
      await loadLeadWorkspace();
      break;
    case "followups":
      await loadFollowUpWorkspace();
      break;
    case "orders":
      if (state.data.activeOrderId) {
        try {
          await ensureOrderDetail(state.data.activeOrderId);
        } catch {
          state.data.activeOrderId = null;
        }
      }
      break;
    case "products":
      if (!state.data.dashboard?.highestGrossingProducts) {
        await loadDashboardData();
      }
      break;
    case "companies":
      break;
    case "nocall":
      break;
    case "reports":
      if (!state.data.dashboard?.leaderboard) {
        await loadDashboardData();
      }
      break;
    default:
      break;
  }
}

function buildViewModel() {
  const user = currentUser();
  const role = currentUserRole();
  const employees = (state.data.employees || []).map(normalizeEmployee);
  const teamEmployees =
    role === "SalesRep"
      ? []
      : employees.filter((employee) => employee.role === "SalesRep" || employee.role === "SalesManager");
  const focusableEmployees =
    role === "SalesRep"
      ? []
      : role === "Admin"
        ? employees.filter((employee) => employee.role === "SalesRep" || employee.role === "SalesManager")
        : employees.filter((employee) => employee.role === "SalesRep");
  const scopedId = scopeEmployeeId();
  const scopeName =
    focusableEmployees.find((employee) => employee.id === scopedId)?.name ||
    currentEmployeeRecord()?.name ||
    state.session.displayName ||
    (user ? `Employee #${user.employeeId}` : "Workspace");

  const leads = [...(state.data.leads || [])].sort((left, right) => compareByDateDesc(left, right, "createdAt"));
  const pagedLeads = paginate(leads, "leads");
  const leadsByStatus = [
    { label: "Contacted", value: 1 },
    { label: "Qualified", value: 2 },
    { label: "Won", value: 4 },
    { label: "Lost", value: 3 },
  ].map((status) => ({
    label: status.label,
    items: pagedLeads.items.filter((lead) => Number(lead.statusValue) === status.value),
  }));

  const activeLead = state.data.activeLeadId ? state.data.leadDetails[String(state.data.activeLeadId)] : null;
  const activeCompany = state.data.activeCompanyId ? state.data.companies.find((item) => item.id === state.data.activeCompanyId) : null;

  const reportEntries = Object.values(state.data.reports).map((report) => ({
    ...report,
    employeeName: visibleEmployeeName(report.employeeId),
  }));
  const canCompleteFollowUps = role === "SalesRep";

  const sortedDailyLeads = [...(state.data.dashboard?.dailyLeads || [])].sort(
    (left, right) => new Date(right.date || 0) - new Date(left.date || 0)
  );
  const sortedOrders = [...(state.data.orders || [])].sort((left, right) => compareByDateDesc(left, right, "createdAt"));
  const sortedCompanies = [...(state.data.companies || [])].sort((left, right) =>
    String(left.name || "").localeCompare(String(right.name || ""))
  );
  const filteredNoCall = [...(state.data.noCallList || [])]
    .filter((entry) => {
      const q = state.filters.noCallSearch.trim().toLowerCase();
      if (!q) return true;
      return [
        entry.contactName,
        entry.contactEmail,
        entry.companyName,
        entry.reason,
      ]
        .filter(Boolean)
        .some((value) => String(value).toLowerCase().includes(q));
    })
    .sort((left, right) => compareByDateDesc(left, right, "createdAt"));
  const pagedDailyLeads = paginate(sortedDailyLeads, "dailyLeads");
  const rosterEmployees =
    role === "Admin" ? teamEmployees : teamEmployees.filter((employee) => employee.role === "SalesRep");
  const pagedRoster = paginate(rosterEmployees, "roster");
  const currentEmployee = currentEmployeeRecord();
  const workspaceEmployee = workspaceEmployeeRecord();
  const filteredOrders = sortedOrders.filter((order) => {
    if (role === "SalesRep") {
      return Number(order.salesRepId) === Number(currentUser()?.employeeId);
    }

    if (!scopedId) {
      return true;
    }

    if (workspaceEmployee?.role === "SalesRep") {
      return Number(order.salesRepId) === Number(workspaceEmployee.id);
    }

    if (workspaceEmployee?.role === "SalesManager") {
      return teamEmployees
        .filter((employee) => employee.role === "SalesRep" && Number(employee.managerId) === Number(workspaceEmployee.id))
        .some((employee) => Number(employee.id) === Number(order.salesRepId));
    }

    return true;
  });
  const activeOrder = state.data.activeOrderId ? filteredOrders.find((item) => item.id === state.data.activeOrderId) : null;
  const resolvedNoCall = filteredNoCall.map((entry) => ({
    ...entry,
    createdByName:
      employeeMap()[entry.createdBy]?.name ||
      (state.data.myTeam || []).find((employee) => employee.id === entry.createdBy)?.name ||
      (entry.createdBy === user.employeeId ? state.session.displayName : null) ||
      null,
  }));
  const pagedOrders = paginate(filteredOrders, "orders");
  const pagedCompanies = paginate(sortedCompanies, "companies");
  const pagedNoCall = paginate(resolvedNoCall, "noCall");
  const pagedToday = paginate(state.data.followupsToday || [], "followupsToday");
  const pagedPending = paginate(state.data.pendingFollowups || [], "followupsPending");
  const inferredCurrentUserName =
    currentEmployee?.name ||
    (role === "SalesManager"
      ? (() => {
          const managerNames = [
            ...new Set(
              [...(state.data.myTeam || []), ...teamEmployees]
                .map((employee) => employee.managerName)
                .filter(Boolean)
            ),
          ];
          return managerNames.length === 1 ? managerNames[0] : null;
        })()
      : null) ||
    state.session.displayName ||
    (user ? `Employee #${user.employeeId}` : "Unknown");
  const assignableFollowupEmployees =
    role === "SalesRep"
      ? ((state.data.myTeam || []).filter((employee) => employee.role === "SalesRep").length
          ? (state.data.myTeam || []).filter((employee) => employee.role === "SalesRep")
          : [
              {
                id: user.employeeId,
                name: inferredCurrentUserName,
                role: "SalesRep",
              },
            ])
      : accessibleSalesReps();
  const eligibleFollowupLeads = leads.filter((lead) => [1, 2].includes(Number(lead.statusValue)));
  const visibleRevenueByRep =
    role === "SalesRep"
      ? (state.data.dashboard?.revenueByRep || []).filter(
          (row) => String(row.salesRepId) === String(user.employeeId)
        )
      : workspaceEmployee?.role === "SalesRep"
        ? (state.data.dashboard?.revenueByRep || []).filter(
            (row) => String(row.salesRepId) === String(scopedId)
          )
        : state.data.dashboard?.revenueByRep || [];
  const visibleRevenueByManager =
    role === "SalesManager"
      ? (state.data.dashboard?.revenueByManager || [])
          .filter((row) => String(row.salesManagerId) === String(user.employeeId))
          .map((row) => ({ ...row, label: inferredCurrentUserName }))
      : workspaceEmployee?.role === "SalesManager"
        ? (state.data.dashboard?.revenueByManager || []).filter(
            (row) => String(row.salesManagerId) === String(scopedId)
          )
        : state.data.dashboard?.revenueByManager || [];

  return {
    role,
    currentUserName: inferredCurrentUserName,
    currentEmployee,
    workspaceEmployee,
    scopedEmployees: focusableEmployees,
    teamEmployees: pagedRoster.items,
    repChoices: accessibleSalesReps(),
    defaultRepId: scopeEmployeeId() || currentUser()?.employeeId || null,
    leadCreateAssigneeId:
      role === "SalesRep"
        ? currentUser()?.employeeId || null
        : workspaceEmployee?.role === "SalesRep"
          ? workspaceEmployee.id
          : accessibleSalesReps()[0]?.id ?? null,
    assignableFollowupEmployees,
    eligibleFollowupLeads,
    scopeName,
    dashboard: {
      leaderboard: [],
      revenueByRep: [],
      revenueByManager: [],
      revenueByCompany: [],
      revenueByIndustry: [],
      highestGrossingProducts: [],
      dailyLeads: [],
      monthlyLeads: [],
      followupsToday: [],
      averageFollowUps: "—",
      orderCount: 0,
      productCount: 0,
      companyCount: 0,
      noCallCount: 0,
      lastMonthRevenue: 0,
      employeePanel: null,
      canShowGlobalAnalytics: false,
      canShowManagerAnalytics: false,
      focusIsSalesRep: false,
      ...(state.data.dashboard || {}),
    },
    groups:
      role === "SalesRep"
        ? []
        : Object.entries(
            teamEmployees.reduce((groups, employee) => {
              const key = employee.role === "SalesManager" ? employee.name : employee.managerName || "Unassigned";
              groups[key] ||= [];
              if (employee.role === "SalesRep") {
                groups[key].push(employee);
              }
              return groups;
            }, {})
          ).map(([title, members]) => ({ title, members })),
    leads: pagedLeads.items,
    columns: leadsByStatus,
    leadPaging: pagedLeads,
    activeLead,
    editableFollowUp: (() => {
      const followupId = state.modal?.followupId;
      if (!followupId) return null;
      const all = [
        ...state.data.followupsToday,
        ...state.data.pendingFollowups,
        ...Object.values(state.data.leadDetails).flatMap((lead) => lead.followUps || []),
      ];
      return all.find((item) => item.id === Number(followupId)) || null;
    })(),
    canCompleteFollowUps,
    orderItems: state.data.orderItems,
    today: pagedToday.items,
    todayPaging: pagedToday,
    pending: pagedPending.items,
    pendingPaging: pagedPending,
    orders: pagedOrders.items,
    orderPaging: pagedOrders,
    activeOrder,
    byRep: visibleRevenueByRep,
    byManager: visibleRevenueByManager,
    products: state.data.products || [],
    highestGrossingProducts: state.data.dashboard?.highestGrossingProducts || [],
    companies: pagedCompanies.items,
    companyPaging: pagedCompanies,
    byCompany: state.data.dashboard?.revenueByCompany || [],
    activeCompany,
    companyDetails: activeCompany ? state.data.companyDetails[String(activeCompany.id)] || {} : {},
    entries: pagedNoCall.items,
    noCallPaging: pagedNoCall,
    leaderboard: state.data.dashboard?.leaderboard || [],
    reports: reportEntries,
    rosterPaging: pagedRoster,
    dailyLeadsPaging: pagedDailyLeads,
    noCallSearch: state.filters.noCallSearch,
    dashboardDailyLeads: pagedDailyLeads.items,
  };
}

function render() {
  app.innerHTML = renderApp(state, buildViewModel());
}

async function refresh() {
  if (!currentUser()) {
    render();
    return;
  }

  setLoading(true);
  resetError();

  try {
    await loadRouteData();
  } catch (error) {
    setError(error);
  } finally {
    state.loading = false;
    render();
  }
}

async function handleFormSubmit(event) {
  const form = event.target.closest("form[data-form]");
  if (!form) return;

  event.preventDefault();
  resetError();

  const formData = new FormData(form);
  const type = form.dataset.form;

  try {
    setLoading(true);

    if (type === "login") {
      await login(formData.get("email"), formData.get("password"));
      return;
    }

    if (type === "lead-create") {
      await api.createLead({
        name: formData.get("name"),
        email: formData.get("email"),
        phone: formData.get("phone") || null,
        companyName: formData.get("companyName"),
        companyIndustry: Number(formData.get("companyIndustry")),
        initialFollowUpDueAt: new Date(formData.get("initialFollowUpDueAt")).toISOString(),
        initialFollowUpNotes: formData.get("initialFollowUpNotes") || null,
        status: Number(formData.get("status")),
        salesRepId: formData.get("salesRepId") ? Number(formData.get("salesRepId")) : null,
      });
      state.modal = null;
      await loadLeadWorkspace();
      if (scopeEmployeeId()) {
        await loadFollowUpWorkspace();
      }
      toast("Lead created.");
    }

    if (type === "followup-create") {
      const leadId = Number(formData.get("leadId"));
      await api.createFollowUp({
        leadId,
        assignedTo: Number(formData.get("assignedTo")),
        dueAt: new Date(formData.get("dueAt")).toISOString(),
        notes: formData.get("notes") || null,
      });
      state.modal = null;
      if (leadId) {
        delete state.data.leadDetails[String(leadId)];
      }
      await loadFollowUpWorkspace();
      await loadLeadWorkspace();
      toast("Follow-up scheduled.");
    }

    if (type === "followup-edit") {
      const id = Number(formData.get("followupId"));
      await api.updateFollowUp(id, {
        dueAt: new Date(formData.get("dueAt")).toISOString(),
        notes: formData.get("notes") || null,
      });
      state.modal = null;
      state.data.leadDetails = {};
      await loadFollowUpWorkspace();
      toast("Follow-up updated.");
    }

    if (type === "followup-complete") {
      const id = Number(formData.get("followupId"));
      const result = Number(formData.get("result"));
      const newDue = formData.get("newFollowUpDueAt");
      await api.completeFollowUp(id, {
        completedAt: new Date(formData.get("completedAt")).toISOString(),
        result,
        newFollowUpDueAt: result === 0 && newDue ? new Date(newDue).toISOString() : null,
        newFollowUpNotes: result === 0 ? formData.get("newFollowUpNotes") || null : null,
      });
      state.modal = null;
      state.data.leadDetails = {};
      await loadFollowUpWorkspace();
      await loadLeadWorkspace();
      toast("Follow-up completed.");
    }

    if (type === "order-create") {
      const leadId = Number(formData.get("leadId"));
      const orderId = await api.createOrder(leadId);
      state.modal = { type: "order-item-create", orderId };
      await bootstrap();
      await ensureLeadDetail(leadId);
      toast("Order created.");
    }

    if (type === "order-item-create") {
      const orderId = Number(formData.get("orderId"));
      await api.createOrderItem({
        orderId,
        productId: Number(formData.get("productId")),
        quantity: Number(formData.get("quantity")),
        discountPercent: Number(formData.get("discountPercent")),
      });
      state.modal = null;
      delete state.data.orderItems[orderId];
      await bootstrap();
      await ensureOrderDetail(orderId);
      if (state.data.activeLeadId) {
        delete state.data.leadDetails[String(state.data.activeLeadId)];
        await ensureLeadDetail(state.data.activeLeadId);
      }
      toast("Order item added.");
    }

    if (type === "product-create") {
      await api.createProduct({
        name: formData.get("name"),
        description: formData.get("description") || null,
        price: Number(formData.get("price")),
      });
      state.modal = null;
      await bootstrap();
      await loadDashboardData();
      toast("Product created.");
    }

    if (type === "company-create") {
      await api.createCompany({
        name: formData.get("name"),
        industry: Number(formData.get("industry")),
      });
      state.modal = null;
      await bootstrap();
      await loadDashboardData();
      toast("Company created.");
    }

    if (type === "report-request") {
      const employeeId = Number(formData.get("employeeId"));
      const startDate = toIsoStartOfDay(formData.get("startDate"));
      const endDate = toIsoEndOfDay(formData.get("endDate"));
      const result = await api.requestActivityReport(employeeId, startDate, endDate);
      state.data.reports[result.reportId] = {
        ...result,
        employeeId,
        startDate,
        endDate,
      };
      state.modal = null;
      toast("Report queued.");
    }

    if (type === "assign-product") {
      const employeeId = Number(formData.get("employeeId"));
      const productId = Number(formData.get("productId"));
      await api.assignEmployeeProduct(employeeId, productId);
      await bootstrap();
      toast("Current product updated.");
    }
  } catch (error) {
    setError(error);
  } finally {
    state.loading = false;
    render();
  }
}

async function handleAction(event) {
  const element = event.target.closest("[data-action]");
  if (!element) return;

  const action = element.dataset.action;

  try {
    if (action === "logout") {
      clearSession();
      resetWorkspaceFilters();
      api.setToken(null);
      Object.assign(state.data, {
        me: null,
        myTeam: [],
        employees: [],
        products: [],
        companies: [],
        orders: [],
        noCallList: [],
        dashboard: null,
        leads: [],
        leadsByRep: {},
        followupsToday: [],
        pendingFollowups: [],
        reports: {},
        orderItems: {},
        companyDetails: {},
        leadDetails: {},
        activeLeadId: null,
        activeOrderId: null,
        activeCompanyId: null,
      });
      state.modal = null;
      state.route = "dashboard";
      navigate("dashboard");
      render();
      return;
    }

    if (action === "scope-change") {
      if (event.type !== "change") return;
      state.filters.workspaceEmployeeId = Number(element.value) || null;
      state.data.activeLeadId = null;
      state.data.activeOrderId = null;
      state.data.activeCompanyId = null;
      resetWorkspacePages();
      await refresh();
      return;
    }

    if (action === "range-change") {
      if (event.type !== "change") return;
      state.filters.dashboardRange = Number(element.value);
      state.filters.pages.dailyLeads = 1;
      await refresh();
      return;
    }

    if (action === "focus-employee") {
      state.filters.workspaceEmployeeId = Number(element.dataset.employeeId);
      state.data.activeLeadId = null;
      state.data.activeOrderId = null;
      state.data.activeCompanyId = null;
      resetWorkspacePages();
      navigate("dashboard");
      await refresh();
      return;
    }

    if (action === "set-page") {
      const key = element.dataset.key;
      const page = Number(element.dataset.page);
      if (key && page > 0) {
        state.filters.pages[key] = page;
        render();
      }
      return;
    }

    if (action === "ncl-search") {
      if (event.type !== "input") return;
      const selectionStart = element.selectionStart ?? null;
      const selectionEnd = element.selectionEnd ?? null;
      state.filters.noCallSearch = element.value || "";
      state.filters.pages.noCall = 1;
      render();
      const nextInput = document.querySelector('[data-action="ncl-search"]');
      if (nextInput instanceof HTMLInputElement) {
        nextInput.focus();
        if (selectionStart != null && selectionEnd != null) {
          nextInput.setSelectionRange(selectionStart, selectionEnd);
        }
      }
      return;
    }

    if (action === "lead-status-change") {
      if (event.type !== "change") return;
      setLoading(true);
      await api.updateLeadStatus(Number(element.dataset.leadId), Number(element.value));
      state.data.leadDetails = {};
      state.data.activeLeadId = Number(element.dataset.leadId);
      await loadLeadWorkspace();
      await loadDashboardData();
      state.loading = false;
      toast("Lead status updated.");
      render();
      return;
    }

    if (action === "open-lead") {
      const leadId = Number(element.dataset.leadId);
      setLoading(true);
      await ensureLeadDetail(leadId);
      state.data.activeLeadId = leadId;
      state.loading = false;
      render();
      return;
    }

    if (action === "close-lead") {
      state.data.activeLeadId = null;
      render();
      return;
    }

    if (action === "set-lead-status") {
      setLoading(true);
      await api.updateLeadStatus(Number(element.dataset.leadId), Number(element.dataset.status));
      state.data.leadDetails = {};
      state.data.activeLeadId = Number(element.dataset.leadId);
      await loadLeadWorkspace();
      await ensureLeadDetail(state.data.activeLeadId);
      state.loading = false;
      toast("Lead status updated.");
      render();
      return;
    }

    if (action === "open-order") {
      const orderId = Number(element.dataset.orderId);
      setLoading(true);
      await ensureOrderDetail(orderId);
      state.data.activeOrderId = orderId;
      state.loading = false;
      render();
      return;
    }

    if (action === "close-order") {
      state.data.activeOrderId = null;
      render();
      return;
    }

    if (action === "open-company") {
      const companyId = Number(element.dataset.companyId);
      setLoading(true);
      await ensureCompanyDetail(companyId);
      state.data.activeCompanyId = companyId;
      state.loading = false;
      render();
      return;
    }

    if (action === "close-company") {
      state.data.activeCompanyId = null;
      render();
      return;
    }

    if (action === "open-modal") {
      state.modal = {
        type: element.dataset.modal,
        leadId: element.dataset.leadId ? Number(element.dataset.leadId) : null,
        followupId: element.dataset.followupId ? Number(element.dataset.followupId) : null,
        orderId: element.dataset.orderId ? Number(element.dataset.orderId) : null,
        result: element.dataset.modal === "followup-complete" ? 0 : null,
      };
      render();
      return;
    }

    if (action === "followup-result-change") {
      if (event.type !== "change") return;
      state.modal = {
        ...(state.modal || {}),
        result: Number(element.value),
      };
      render();
      return;
    }

    if (action === "close-modal") {
      state.modal = null;
      render();
      return;
    }

    if (action === "refresh-report") {
      const reportId = element.dataset.reportId;
      const latest = await api.getActivityReport(reportId);
      const previous = state.data.reports[reportId] || {};
      state.data.reports[reportId] = { ...previous, ...latest };
      render();
      return;
    }

    if (action === "download-report") {
      const reportId = element.dataset.reportId;
      const { blob, fileName } = await api.downloadActivityReport(reportId);
      downloadBlob(blob, fileName);
      return;
    }
  } catch (error) {
    state.loading = false;
    setError(error);
    render();
  }
}

window.addEventListener("hashchange", async () => {
  setRouteFromHash();
  await refresh();
});

document.addEventListener("submit", handleFormSubmit);
document.addEventListener("click", handleAction);
document.addEventListener("change", handleAction);
document.addEventListener("input", handleAction);

(async function init() {
  setRouteFromHash();

  if (state.session.token && state.session.user) {
    try {
      await bootstrap();
      await loadRouteData();
    } catch (error) {
      clearSession();
      api.setToken(null);
      state.error = "";
    }
  }

  render();
})();
