import {
  formatDate,
  normalizeRole,
} from "@/lib/utils";
import {
  followupResults,
  industries,
  leadStatuses,
  reportStatusLabels,
} from "@/lib/app-constants";

export function getSortParams(sort) {
  return sort?.sortBy
    ? { sortBy: sort.sortBy, sortDirection: sort.sortDirection || "desc" }
    : {};
}

export function nextSort(currentSort, sortBy, defaultDirection = "asc") {
  if (currentSort?.sortBy !== sortBy) {
    return { sortBy, sortDirection: defaultDirection };
  }

  return {
    sortBy,
    sortDirection: currentSort.sortDirection === "asc" ? "desc" : "asc",
  };
}

export function sortableColumn(label, sortBy, sort, setSort, setPage, defaultDirection = "asc") {
  return {
    label,
    sortBy,
    sortDirection: sort?.sortBy === sortBy ? sort.sortDirection : null,
    onSort: () => {
      setSort((current) => nextSort(current, sortBy, defaultDirection));
      setPage?.(1);
    },
  };
}

export function loadStoredJson(key, fallback) {
  try {
    const raw = sessionStorage.getItem(key);
    return raw ? JSON.parse(raw) : fallback;
  } catch {
    return fallback;
  }
}

export function formatPercent(value) {
  const number = Number(value || 0);
  return `${number % 1 === 0 ? number.toFixed(0) : number.toFixed(1)}%`;
}

export function formatMoneyFixed(value) {
  return new Intl.NumberFormat("en-US", {
    currency: "USD",
    maximumFractionDigits: 2,
    minimumFractionDigits: 2,
    style: "currency",
  }).format(Number(value || 0));
}

export function getCommissionProgress(commission) {
  const revenue = Number(commission?.totalRevenue || 0);
  const currentThreshold = Number(commission?.currentThreshold || 0);
  const currentRatePercent = Number(commission?.commissionRatePercent || 0);
  const nextThreshold =
    commission?.nextThreshold == null ? null : Number(commission.nextThreshold);
  const nextRatePercent =
    commission?.nextCommissionRatePercent == null
      ? null
      : Number(commission.nextCommissionRatePercent);

  if (nextThreshold == null || nextRatePercent == null) {
    return {
      currentRatePercent,
      nextRatePercent: null,
      nextThreshold: null,
      progressPercent: 100,
      remainingRevenue: 0,
    };
  }

  const span = nextThreshold - currentThreshold;
  const progressed = Math.max(0, revenue - currentThreshold);

  return {
    currentRatePercent,
    nextRatePercent,
    nextThreshold,
    progressPercent: span <= 0 ? 100 : Math.max(0, Math.min(100, (progressed / span) * 100)),
    remainingRevenue: Math.max(0, nextThreshold - revenue),
  };
}

export function saveStoredJson(key, value) {
  sessionStorage.setItem(key, JSON.stringify(value));
}

export function normalizeEmployee(employee) {
  if (!employee) {
    return null;
  }

  return {
    ...employee,
    role: normalizeRole(employee.role),
  };
}

export async function loadAllPagedItems(fetchPage, params = {}, pageSize = 50) {
  const firstPage = await fetchPage({ ...params, page: 1, pageSize });
  const items = [...(firstPage.items || [])];

  for (let page = 2; page <= Number(firstPage.totalPages || 1); page += 1) {
    const nextPage = await fetchPage({ ...params, page, pageSize });
    items.push(...(nextPage.items || []));
  }

  return items;
}

export async function loadAllPages(fetchPage, params = {}, pageSize = 50) {
  const items = await loadAllPagedItems(fetchPage, params, pageSize);
  return items.map(normalizeEmployee).filter(Boolean);
}

export function compactEmployee(employee) {
  if (!employee) {
    return null;
  }

  return {
    id: employee.id,
    managerId: employee.managerId,
    name: employee.name,
    role: normalizeRole(employee.role),
  };
}

export function canUseFocusEmployee(employee, currentRole) {
  const role = normalizeRole(employee?.role);

  if (currentRole === "Admin") {
    return role === "SalesManager" || role === "SalesRep";
  }

  if (currentRole === "SalesManager") {
    return role === "SalesRep";
  }

  return false;
}

export function clearWorkspaceFocus(current, refreshDashboard = false) {
  return {
    ...current,
    focusEmployee: null,
    focusEmployeeId: null,
    ...(refreshDashboard
      ? { dataRefreshTick: Number(current.dataRefreshTick || 0) + 1 }
      : {}),
  };
}

export function getLeaderboardRankStyle(rank) {
  return (
    {
      1: {
        badge: "border-amber-300/40 bg-amber-400/15 text-amber-100 shadow-[0_0_30px_rgba(251,191,36,0.15)]",
        row: "border-amber-300/25 bg-[rgba(251,191,36,0.06)]",
      },
      2: {
        badge: "border-cyan-100/55 bg-cyan-100/18 text-cyan-50 shadow-[0_0_34px_rgba(224,242,254,0.18)]",
        row: "border-cyan-100/30 bg-[rgba(224,242,254,0.06)]",
      },
      3: {
        badge: "border-orange-300/35 bg-orange-500/12 text-orange-100 shadow-[0_0_30px_rgba(249,115,22,0.12)]",
        row: "border-orange-300/20 bg-[rgba(249,115,22,0.06)]",
      },
    }[Number(rank)] || {
      badge: "border-white/8 bg-white/6 text-white",
      row: "border-white/8 bg-[var(--panel-soft)]",
    }
  );
}

export function shouldShowDescriptionDisclosure(description) {
  return String(description || "").trim().length > 72;
}

export function formatIndustry(value) {
  return industries.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

export function formatCompanyIndustry(company) {
  return company?.customIndustryName || formatIndustry(company?.industry);
}

export function formatLeadContactLine(lead) {
  const phone = lead?.phone || lead?.contactPhone || lead?.contactPhoneNumber;
  return phone ? `${lead.contactEmail} · ${phone}` : lead.contactEmail;
}

export function formatPursuitPeriod(item) {
  return `${formatDate(item.createdAt)} - ${
    item.lastCompletedFollowUpAt ? formatDate(item.lastCompletedFollowUpAt) : ""
  }`;
}

export function formatLeadStatus(value) {
  return leadStatuses.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

export function formatFollowupResult(value) {
  return followupResults.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

export function formatReportStatus(value) {
  return reportStatusLabels[value] || String(value || "Unknown");
}

export function requiresRepScope(currentRole, currentUser, scopeEmployee) {
  if (currentRole === "SalesRep") {
    return { employeeId: currentUser.employeeId, valid: true };
  }

  if (scopeEmployee?.role === "SalesRep") {
    return { employeeId: scopeEmployee.id, valid: true };
  }

  return { employeeId: null, valid: false };
}
