import { buildSearch, readPagination } from "./utils";

const apiBaseUrl = window.__APP_CONFIG__?.apiUrl || "http://localhost:5000/api";

function resolveApiUrl(url) {
  if (!url) {
    return null;
  }

  if (/^https?:\/\//i.test(url)) {
    return url;
  }

  return new URL(url, window.location.origin).toString();
}

async function parseError(response) {
  let message = `Request failed (${response.status})`;

  try {
    const body = await response.json();
    message = body.error || body.message || message;
  } catch {
    if (response.statusText) {
      message = response.statusText;
    }
  }

  const error = new Error(message);
  error.status = response.status;
  throw error;
}

async function request(path, { token, paged = false, ...options } = {}) {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(options.headers || {}),
    },
  });

  if (!response.ok) {
    await parseError(response);
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get("content-type") || "";
  if (!contentType.includes("application/json")) {
    return response.text();
  }

  const body = await response.json();

  if (!paged) {
    return body;
  }

  return {
    items: body,
    ...readPagination(response.headers),
  };
}

export function createApi(token) {
  return {
    login(email, password) {
      return request("/auth/login", {
        body: JSON.stringify({ email, password }),
        method: "POST",
      });
    },

    getMe() {
      return request("/auth/me", { token });
    },

    getMyTeam(params = {}) {
      return request(`/auth/me/team${buildSearch(params)}`, { paged: true, token });
    },

    getEmployees(params = {}) {
      return request(`/Employees${buildSearch(params)}`, { paged: true, token });
    },

    assignEmployeeProduct(employeeId, productId) {
      return request(`/Employees/${employeeId}/assign-product`, {
        body: JSON.stringify({ productId }),
        method: "PATCH",
        token,
      });
    },

    getLeadsBySalesRep(employeeId, params = {}) {
      return request(`/Leads/by-salesrep/${employeeId}${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getLeadById(leadId) {
      return request(`/Leads/${leadId}`, { token });
    },

    createLead(payload) {
      return request("/Leads", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
      });
    },

    updateLeadStatus(id, status) {
      return request(`/Leads/${id}/status`, {
        body: JSON.stringify({ status }),
        method: "PUT",
        token,
      });
    },

    getFollowUpsByLead(leadId, params = {}) {
      return request(`/FollowUps/lead/${leadId}${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getPendingFollowUps(employeeId, params = {}) {
      return request(`/FollowUps/pending/${employeeId}${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getFollowUpsToday(params = {}) {
      return request(`/FollowUps/today${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    createFollowUp(payload) {
      return request("/FollowUps", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
      });
    },

    updateFollowUp(id, payload) {
      return request(`/FollowUps/${id}`, {
        body: JSON.stringify(payload),
        method: "PUT",
        token,
      });
    },

    completeFollowUp(id, payload) {
      return request(`/FollowUps/${id}/complete`, {
        body: JSON.stringify(payload),
        method: "PATCH",
        token,
      });
    },

    getOrders(params = {}) {
      return request(`/Orders${buildSearch(params)}`, { paged: true, token });
    },

    getOrderById(orderId) {
      return request(`/Orders/${orderId}`, { token });
    },

    getOrderItemsByOrder(orderId) {
      return request(`/OrderItems/order/${orderId}`, { token });
    },

    createOrder(leadId) {
      return request("/Orders", {
        body: JSON.stringify({ leadId }),
        method: "POST",
        token,
      });
    },

    createOrderItem(payload) {
      return request("/OrderItems", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
      });
    },

    getProducts(params = {}) {
      return request(`/Products${buildSearch(params)}`, { paged: true, token });
    },

    createProduct(payload) {
      return request("/Products", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
      });
    },

    updateProduct(productId, payload) {
      return request(`/Products/${productId}`, {
        body: JSON.stringify(payload),
        method: "PUT",
        token,
      });
    },

    getCompanies(params = {}) {
      return request(`/Companies${buildSearch(params)}`, { paged: true, token });
    },

    createCompany(payload) {
      return request("/Companies", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
      });
    },

    getContactsByCompany(companyId, params = {}) {
      return request(`/Contacts/company/${companyId}${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getOrdersByCompany(companyId, params = {}) {
      return request(`/Orders/company/${companyId}${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getNoCallList(params = {}) {
      return request(`/NoCallList${buildSearch(params)}`, { paged: true, token });
    },

    getQuarterlyLeaderboard() {
      return request("/Analytics/leaderboard/quarterly", { token });
    },

    getHighestGrossingProducts(params = {}) {
      return request(`/Analytics/highest-grossing-products${buildSearch(params)}`, { token });
    },

    getRevenueBySalesRep(params = {}) {
      return request(`/Analytics/revenue/sales-rep${buildSearch(params)}`, { token });
    },

    getRevenueBySalesManager(params = {}) {
      return request(`/Analytics/revenue/sales-manager${buildSearch(params)}`, { token });
    },

    getRevenueByCompany(params = {}) {
      return request(`/Analytics/revenue/company${buildSearch(params)}`, { token });
    },

    getRevenueByIndustry(params = {}) {
      return request(`/Analytics/revenue/industry${buildSearch(params)}`, { token });
    },

    getDailyLoggedLeads(params = {}) {
      return request(`/Analytics/leads/daily${buildSearch(params)}`, { token });
    },

    getMonthlyLoggedLeads(params = {}) {
      return request(`/Analytics/leads/monthly${buildSearch(params)}`, { token });
    },

    getAverageFollowUpsUntilDecision() {
      return request("/Analytics/followups/average-until-decision", { token });
    },

    getLastMonthSummary() {
      return request("/Analytics/summary/last-month", { token });
    },

    getCommissionPreview(employeeId) {
      return request(`/Analytics/commission-preview/${employeeId}`, { token });
    },

    requestActivityReport(employeeId, startDate, endDate) {
      return request(
        `/Analytics/activity-report/${employeeId}${buildSearch({ endDate, startDate })}`,
        {
          method: "POST",
          token,
        }
      );
    },

    getActivityReports(params = {}) {
      return request(`/Analytics/activity-report${buildSearch(params)}`, {
        paged: true,
        token,
      });
    },

    getActivityReport(reportId) {
      return request(`/Analytics/activity-report/${reportId}`, { token }).then((result) => ({
        ...result,
        downloadUrl: resolveApiUrl(result.downloadUrl),
      }));
    },

    async downloadActivityReport(reportId) {
      const response = await fetch(`${apiBaseUrl}/Analytics/activity-report/${reportId}/file`, {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      });

      if (!response.ok) {
        await parseError(response);
      }

      const disposition = response.headers.get("content-disposition") || "";
      const match = disposition.match(/filename="?([^"]+)"?/i);
      const fileName = match?.[1] || `activity-report-${reportId}.csv`;
      const blob = await response.blob();

      return { blob, fileName };
    },
  };
}
