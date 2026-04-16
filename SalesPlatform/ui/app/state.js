export const state = {
  session: {
    token: null,
    user: null,
    displayName: null,
  },
  route: "dashboard",
  loading: false,
  error: "",
  toast: "",
  modal: null,
  filters: {
    dashboardRange: 30,
    workspaceEmployeeId: null,
    noCallSearch: "",
    pages: {
      dailyLeads: 1,
      roster: 1,
      leads: 1,
      followupsToday: 1,
      followupsPending: 1,
      orders: 1,
      companies: 1,
      noCall: 1,
    },
  },
  data: {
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
  },
};

export function loadSession() {
  try {
    const raw = sessionStorage.getItem("sales-platform-ui-session");
    if (!raw) return;
    const parsed = JSON.parse(raw);
    state.session = parsed;
  } catch {
    sessionStorage.removeItem("sales-platform-ui-session");
  }
}

export function persistSession() {
  sessionStorage.setItem("sales-platform-ui-session", JSON.stringify(state.session));
}

export function clearSession() {
  state.session = { token: null, user: null, displayName: null };
  persistSession();
}

export function resetWorkspaceFilters() {
  state.filters.workspaceEmployeeId = null;
  state.filters.noCallSearch = "";
  state.filters.pages = {
    dailyLeads: 1,
    roster: 1,
    leads: 1,
    followupsToday: 1,
    followupsPending: 1,
    orders: 1,
    companies: 1,
    noCall: 1,
  };
}
