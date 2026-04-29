import { clsx } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs) {
  return twMerge(clsx(inputs));
}

export function normalizeRole(value) {
  if (value == null || value === "") {
    return null;
  }

  if (typeof value === "string" && Number.isNaN(Number(value))) {
    return value;
  }

  return (
    {
      0: "SalesRep",
      1: "SalesManager",
      2: "Admin",
    }[Number(value)] ?? String(value)
  );
}

export function decodeJwt(token) {
  const [, payload] = token.split(".");
  if (!payload) {
    throw new Error("Invalid token payload.");
  }

  const normalized = payload.replaceAll("-", "+").replaceAll("_", "/");
  const decoded = atob(normalized);
  const json = decodeURIComponent(
    Array.from(decoded)
      .map((char) => `%${char.charCodeAt(0).toString(16).padStart(2, "0")}`)
      .join("")
  );
  const parsed = JSON.parse(json);

  return {
    employeeId: Number(parsed.employeeId || parsed.sub || parsed.nameid),
    role: parsed.role || parsed["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"],
    exp: Number(parsed.exp || 0),
  };
}

export function formatDate(value) {
  if (!value) {
    return "—";
  }

  return new Intl.DateTimeFormat("en-US", {
    day: "numeric",
    month: "short",
    year: "numeric",
  }).format(new Date(value));
}

export function formatDateTime(value) {
  if (!value) {
    return "—";
  }

  return new Intl.DateTimeFormat("en-US", {
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    month: "short",
    year: "numeric",
  }).format(new Date(value));
}

export function formatMoney(value) {
  return new Intl.NumberFormat("en-US", {
    currency: "USD",
    maximumFractionDigits: 2,
    minimumFractionDigits: 0,
    style: "currency",
  }).format(Number(value || 0));
}

export function formatRole(value) {
  const normalized = normalizeRole(value);

  if (normalized === "Admin") {
    return "Super Admin";
  }

  if (normalized === "SalesRep") {
    return "Sales Rep";
  }

  if (normalized === "SalesManager") {
    return "Sales Manager";
  }

  return value || "Unknown";
}

export function initials(value) {
  return String(value || "?")
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() || "")
    .join("");
}

export function toLocalDateKey(value) {
  const date = new Date(value);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

export function todayLocalKey() {
  return toLocalDateKey(new Date());
}

export function daysAgo(days) {
  const value = new Date();
  value.setDate(value.getDate() - days);
  return value.toISOString();
}

export function startOfDayIso(value) {
  const date = new Date(value);
  date.setHours(0, 0, 0, 0);
  return date.toISOString();
}

export function endOfDayIso(value) {
  const date = new Date(value);
  date.setHours(23, 59, 59, 999);
  return date.toISOString();
}

export function todayInputValue() {
  return new Date().toISOString().slice(0, 10);
}

export function compareDateDesc(left, right, field = "createdAt") {
  return new Date(right?.[field] || 0).getTime() - new Date(left?.[field] || 0).getTime();
}

export function compareDueAsc(left, right) {
  return new Date(left?.dueAt || 0).getTime() - new Date(right?.dueAt || 0).getTime();
}

export function readPagination(headers) {
  return {
    page: Number(headers.get("X-Page") || 1),
    pageSize: Number(headers.get("X-Page-Size") || 50),
    totalCount: Number(headers.get("X-Total-Count") || 0),
    totalPages: Number(headers.get("X-Total-Pages") || 1),
  };
}

export function buildSearch(params) {
  const search = new URLSearchParams();

  for (const [key, value] of Object.entries(params || {})) {
    if (value === null || value === undefined || value === "") {
      continue;
    }

    search.set(key, String(value));
  }

  const result = search.toString();
  return result ? `?${result}` : "";
}
