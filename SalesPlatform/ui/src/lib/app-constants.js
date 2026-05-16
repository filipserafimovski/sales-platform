export const sessionKey = "sales-platform-ui-v2-session";
export const workspaceKey = "sales-platform-ui-v2-workspace";
export const operationalPageSize = 10;
export const pageSizeOptions = [10, 25, 50, 100];
export const softDeletedLeadTargetError =
  "Contact or company already exists but is marked for deletion";
export const softDeletedCompanyError = "Company already exists but is marked for deletion";

export const industries = [
  { label: "Tech", value: 0 },
  { label: "Finance", value: 1 },
  { label: "Healthcare", value: 2 },
  { label: "Retail", value: 3 },
  { label: "Other", value: 4 },
];

export const leadStatuses = [
  { label: "Contacted", value: 1 },
  { label: "Qualified", value: 2 },
  { label: "Lost", value: 3 },
  { label: "Won", value: 4 },
];

export const followupResults = [
  { label: "Not Ready", value: 0 },
  { label: "Bought", value: 1 },
  { label: "Declined", value: 2 },
];

export const defaultSort = { sortBy: null, sortDirection: "desc" };

export const reportStatusLabels = {
  0: "Queued",
  1: "Processing",
  2: "Completed",
  3: "Failed",
  Completed: "Completed",
  Failed: "Failed",
  Processing: "Processing",
  Queued: "Queued",
};
