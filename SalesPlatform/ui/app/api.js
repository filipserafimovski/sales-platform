export const apiBaseUrl = window.__APP_CONFIG__?.apiUrl || "http://localhost:5000/api";

function resolveApiUrl(url) {
  if (!url) {
    return null;
  }

  if (/^https?:\/\//i.test(url)) {
    return url;
  }

  return new URL(url, window.location.origin).toString();
}

async function request(path, options = {}) {
  const headers = {
    "Content-Type": "application/json",
    ...(options.headers || {}),
  };

  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    let message = `Request failed (${response.status})`;

    try {
      const errorBody = await response.json();
      message = errorBody.error || errorBody.message || message;
    } catch {
      if (response.statusText) {
        message = response.statusText;
      }
    }

    const error = new Error(message);
    error.status = response.status;
    throw error;
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("application/json")) {
    return response.json();
  }

  return response.text();
}

export const api = {
  setToken(token) {
    this.token = token;
  },

  token: null,

  authHeaders() {
    return this.token ? { Authorization: `Bearer ${this.token}` } : {};
  },

  get(path) {
    return request(path, { headers: this.authHeaders() });
  },

  post(path, body) {
    return request(path, {
      method: "POST",
      headers: this.authHeaders(),
      body: JSON.stringify(body),
    });
  },

  put(path, body) {
    return request(path, {
      method: "PUT",
      headers: this.authHeaders(),
      body: JSON.stringify(body),
    });
  },

  patch(path, body) {
    return request(path, {
      method: "PATCH",
      headers: this.authHeaders(),
      body: JSON.stringify(body),
    });
  },

  delete(path) {
    return request(path, {
      method: "DELETE",
      headers: this.authHeaders(),
    });
  },

  login(email, password) {
    return request("/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    });
  },

  getMe() {
    return this.get("/auth/me");
  },

  getMyTeam() {
    return this.get("/auth/me/team");
  },

  getEmployees() {
    return this.get("/Employees");
  },

  assignEmployeeProduct(employeeId, productId) {
    return this.patch(`/Employees/${employeeId}/assign-product`, { productId });
  },

  getProducts() {
    return this.get("/Products");
  },

  createProduct(payload) {
    return this.post("/Products", payload);
  },

  getCompanies() {
    return this.get("/Companies");
  },

  createCompany(payload) {
    return this.post("/Companies", payload);
  },

  getContactsByCompany(companyId) {
    return this.get(`/Contacts/company/${companyId}`);
  },

  getNoCallList() {
    return this.get("/NoCallList");
  },

  getOrders() {
    return this.get("/Orders");
  },

  getOrderById(id) {
    return this.get(`/Orders/${id}`);
  },

  getOrderItemsByOrder(orderId) {
    return this.get(`/OrderItems/order/${orderId}`);
  },

  getLeadById(id) {
    return this.get(`/Leads/${id}`);
  },

  getLeadsBySalesRep(employeeId) {
    return this.get(`/Leads/by-salesrep/${employeeId}`);
  },

  createLead(payload) {
    return this.post("/Leads", payload);
  },

  updateLeadStatus(id, status) {
    return this.put(`/Leads/${id}/status`, { status });
  },

  getFollowUpsByLead(leadId) {
    return this.get(`/FollowUps/lead/${leadId}`);
  },

  getPendingFollowUps(employeeId) {
    return this.get(`/FollowUps/pending/${employeeId}`);
  },

  getFollowUpsToday() {
    return this.get("/FollowUps/today");
  },

  createFollowUp(payload) {
    return this.post("/FollowUps", payload);
  },

  updateFollowUp(id, payload) {
    return this.put(`/FollowUps/${id}`, payload);
  },

  completeFollowUp(id, payload) {
    return this.patch(`/FollowUps/${id}/complete`, payload);
  },

  createOrder(leadId) {
    return this.post("/Orders", { leadId });
  },

  createOrderItem(payload) {
    return this.post("/OrderItems", payload);
  },

  getHighestGrossingProducts(query = "") {
    return this.get(`/Analytics/highest-grossing-products${query}`);
  },

  getRevenueBySalesRep(query = "") {
    return this.get(`/Analytics/revenue/sales-rep${query}`);
  },

  getRevenueBySalesManager(query = "") {
    return this.get(`/Analytics/revenue/sales-manager${query}`);
  },

  getRevenueByCompany(query = "") {
    return this.get(`/Analytics/revenue/company${query}`);
  },

  getRevenueByIndustry(query = "") {
    return this.get(`/Analytics/revenue/industry${query}`);
  },

  getDailyLoggedLeads(query = "") {
    return this.get(`/Analytics/leads/daily${query}`);
  },

  getMonthlyLoggedLeads(query = "") {
    return this.get(`/Analytics/leads/monthly${query}`);
  },

  getAverageFollowUpsUntilDecision() {
    return this.get("/Analytics/followups/average-until-decision");
  },

  getCommissionPreview(employeeId) {
    return this.get(`/Analytics/commission-preview/${employeeId}`);
  },

  getLastMonthSummary() {
    return this.get("/Analytics/summary/last-month");
  },

  getQuarterlyLeaderboard() {
    return this.get("/Analytics/leaderboard/quarterly");
  },

  requestActivityReport(employeeId, startDate, endDate) {
    const query = new URLSearchParams({ startDate, endDate }).toString();
    return this.post(`/Analytics/activity-report/${employeeId}?${query}`);
  },

  getActivityReports() {
    return this.get("/Analytics/activity-report");
  },

  getActivityReport(reportId) {
    return this.get(`/Analytics/activity-report/${reportId}`).then((result) => ({
      ...result,
      downloadUrl: resolveApiUrl(result.downloadUrl),
    }));
  },

  async downloadActivityReport(reportId) {
    const response = await fetch(`${apiBaseUrl}/Analytics/activity-report/${reportId}/file`, {
      headers: this.authHeaders(),
    });

    if (!response.ok) {
      const error = new Error(`Request failed (${response.status})`);
      error.status = response.status;
      throw error;
    }

    const disposition = response.headers.get("content-disposition") || "";
    const match = disposition.match(/filename="?([^"]+)"?/i);
    const fileName = match?.[1] || `activity-report-${reportId}.csv`;
    const blob = await response.blob();
    return { blob, fileName };
  },
};
