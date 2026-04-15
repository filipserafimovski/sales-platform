export const APP_NAME = "Sales Platform";

export const ROUTES = [
  "dashboard",
  "team",
  "leads",
  "followups",
  "orders",
  "products",
  "companies",
  "nocall",
  "reports",
];

export const ROLE_LABELS = {
  Admin: "Administrator",
  SalesManager: "Sales Manager",
  SalesRep: "Sales Rep",
};

export const LEAD_STATUS = [
  { value: 1, label: "Contacted" },
  { value: 2, label: "Qualified" },
  { value: 3, label: "Lost" },
  { value: 4, label: "Won" },
];

export const FOLLOWUP_RESULTS = [
  { value: 0, label: "Not Ready" },
  { value: 1, label: "Bought" },
  { value: 2, label: "Declined" },
];

export const INDUSTRIES = [
  { value: 0, label: "Tech" },
  { value: 1, label: "Finance" },
  { value: 2, label: "Healthcare" },
  { value: 3, label: "Retail" },
  { value: 4, label: "Other" },
];

export const REPORT_STATUS = {
  0: "Queued",
  1: "Processing",
  2: "Completed",
  3: "Failed",
};

export const NAV_ITEMS = [
  { key: "dashboard", label: "Overview" },
  { key: "team", label: "Team" },
  { key: "leads", label: "Leads" },
  { key: "followups", label: "Follow-Ups" },
  { key: "orders", label: "Orders" },
  { key: "products", label: "Products" },
  { key: "companies", label: "Companies" },
  { key: "nocall", label: "No-Call List" },
  { key: "reports", label: "Reports" },
];

export function industryLabel(value) {
  if (typeof value === "string" && Number.isNaN(Number(value))) {
    return value;
  }

  return INDUSTRIES.find((item) => item.value === Number(value))?.label ?? "Unknown";
}

export function leadStatusLabel(value) {
  return LEAD_STATUS.find((item) => item.value === Number(value))?.label ?? String(value);
}

export function followUpResultLabel(value) {
  return FOLLOWUP_RESULTS.find((item) => item.value === Number(value))?.label ?? String(value);
}
