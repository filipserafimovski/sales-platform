export function decodeJwt(token) {
  const [, payload] = token.split(".");
  if (!payload) {
    throw new Error("Invalid token.");
  }

  const normalized = payload.replace(/-/g, "+").replace(/_/g, "/");
  const decoded = atob(normalized.padEnd(Math.ceil(normalized.length / 4) * 4, "="));
  const json = JSON.parse(decoded);

  return {
    employeeId: Number(json.employeeId),
    role: json["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"],
  };
}

export function normalizeRole(value) {
  if (value == null || value === "") return null;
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

export function daysAgo(days) {
  const value = new Date();
  value.setDate(value.getDate() - days);
  return value.toISOString();
}

export function todayIsoLocal() {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

export function toIsoEndOfDay(localDate) {
  const value = new Date(`${localDate}T23:59:59`);
  return value.toISOString();
}

export function toIsoStartOfDay(localDate) {
  const value = new Date(`${localDate}T00:00:00`);
  return value.toISOString();
}

export function uniqueBy(items, keyFn) {
  const seen = new Set();
  return items.filter((item) => {
    const key = keyFn(item);
    if (seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}
