import { REPORT_STATUS, ROLE_LABELS } from "./constants.js";
import { normalizeRole } from "./utils.js";

const money = new Intl.NumberFormat("en-US", {
  style: "currency",
  currency: "USD",
  maximumFractionDigits: 0,
});

const shortDate = new Intl.DateTimeFormat("en-US", {
  month: "short",
  day: "numeric",
  year: "numeric",
});

const shortDateTime = new Intl.DateTimeFormat("en-US", {
  month: "short",
  day: "numeric",
  hour: "numeric",
  minute: "2-digit",
});

export function formatMoney(value) {
  return money.format(Number(value || 0));
}

export function formatDate(value) {
  if (!value) return "—";
  return shortDate.format(new Date(value));
}

export function formatDateTime(value) {
  if (!value) return "—";
  return shortDateTime.format(new Date(value));
}

export function formatRole(role) {
  const normalizedRole = normalizeRole(role);
  return ROLE_LABELS[normalizedRole] ?? normalizedRole ?? "Unknown";
}

export function formatReportStatus(value) {
  if (typeof value === "string") return value;
  return REPORT_STATUS[value] ?? "Unknown";
}

export function formatPercent(value) {
  return `${Number(value || 0)}%`;
}

export function initials(name) {
  return String(name || "")
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join("");
}
