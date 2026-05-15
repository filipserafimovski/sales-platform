import { buildSearch, readPagination } from "./utils";

const apiBaseUrl = window.__APP_CONFIG__?.apiUrl || "http://localhost:5000/api";
const tenantSessionHeaderName = "X-Tenant-Session-Id";

function resolveApiUrl(url) {
  if (!url) {
    return null;
  }

  if (/^https?:\/\//i.test(url)) {
    return url;
  }

  return new URL(url, window.location.origin).toString();
}

function readContentDispositionFileName(disposition, fallback) {
  const encodedMatch = disposition.match(/(?:^|;)\s*filename\*=([^;]+)/i);
  if (encodedMatch) {
    const encoded = encodedMatch[1].trim().replace(/^"|"$/g, "");
    const value = encoded.replace(/^UTF-8''/i, "");

    try {
      return decodeURIComponent(value);
    } catch {
      return value || fallback;
    }
  }

  const match = disposition.match(/(?:^|;)\s*filename=([^;]+)/i);
  return match?.[1]?.trim().replace(/^"|"$/g, "") || fallback;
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

async function request(path, { token, tenantSessionId, paged = false, ...options } = {}) {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...options,
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(tenantSessionId ? { [tenantSessionHeaderName]: tenantSessionId } : {}),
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

export function createApi(token, tenantSessionId = null) {
  return {
    login(email, password) {
      return request("/auth/login", {
        body: JSON.stringify({ email, password }),
        method: "POST",
        tenantSessionId,
      });
    },

    getMe() {
      return request("/auth/me", { token, tenantSessionId });
    },

    startReviewerSession(turnstileToken) {
      return request("/reviewer-provisioning/sessions", {
        body: JSON.stringify({ turnstileToken }),
        method: "POST",
      });
    },

    getReviewerSession(sessionId) {
      return request(`/reviewer-provisioning/sessions/${sessionId}`);
    },

    getMyTeam(params = {}) {
      return request(`/auth/me/team${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    getEmployees(params = {}) {
      return request(`/Employees${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    assignEmployeeProduct(employeeId, productId) {
      return request(`/Employees/${employeeId}/assign-product`, {
        body: JSON.stringify({ productId }),
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    assignEmployeeManager(employeeId, managerId) {
      return request(`/Employees/${employeeId}/assign-manager`, {
        body: JSON.stringify({ managerId }),
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    deactivateEmployee(employeeId) {
      return request(`/Employees/${employeeId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getInactiveEmployees(params = {}) {
      return request(`/Employees/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    reactivateEmployee(employeeId) {
      return request(`/Employees/${employeeId}/reactivate`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteEmployee(employeeId) {
      return request(`/Employees/${employeeId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    reassignEmployees(fromManagerId, toManagerId) {
      return request("/Employees/reassign", {
        body: JSON.stringify({ fromManagerId, toManagerId }),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    getBusinessPolicy() {
      return request("/BusinessPolicy", { token, tenantSessionId });
    },

    getLeadsBySalesRep(employeeId, params = {}) {
      return request(`/Leads/by-salesrep/${employeeId}${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    getLeadById(leadId) {
      return request(`/Leads/${leadId}`, { token, tenantSessionId });
    },

    getContactLeadHistory(contactId, params = {}) {
      return request(`/Leads/by-contact/${contactId}/history${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    createLead(payload) {
      return request("/Leads", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    softDeleteLead(leadId) {
      return request(`/Leads/${leadId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getDeletedLeads(params = {}) {
      return request(`/Leads/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    restoreLead(leadId) {
      return request(`/Leads/${leadId}/restore`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteLead(leadId) {
      return request(`/Leads/${leadId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    updateLeadStatus(id, status) {
      return request(`/Leads/${id}/status`, {
        body: JSON.stringify({ status }),
        method: "PUT",
        token,
        tenantSessionId,
      });
    },

    getFollowUpsByLead(leadId, params = {}) {
      return request(`/FollowUps/lead/${leadId}${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    getPendingFollowUps(employeeId, params = {}) {
      return request(`/FollowUps/pending/${employeeId}${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    getFollowUpsToday(params = {}) {
      return request(`/FollowUps/today${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    createFollowUp(payload) {
      return request("/FollowUps", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    updateFollowUp(id, payload) {
      return request(`/FollowUps/${id}`, {
        body: JSON.stringify(payload),
        method: "PUT",
        token,
        tenantSessionId,
      });
    },

    completeFollowUp(id, payload) {
      return request(`/FollowUps/${id}/complete`, {
        body: JSON.stringify(payload),
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    softDeleteFollowUp(id) {
      return request(`/FollowUps/${id}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getOrders(params = {}) {
      return request(`/Orders${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    getOrderById(orderId) {
      return request(`/Orders/${orderId}`, { token, tenantSessionId });
    },

    getOrderItemsByOrder(orderId) {
      return request(`/OrderItems/order/${orderId}`, { token, tenantSessionId });
    },

    createOrder(leadId) {
      return request("/Orders", {
        body: JSON.stringify({ leadId }),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    updateOrderLock(orderId, isLocked) {
      return request(`/Orders/${orderId}/lock`, {
        body: JSON.stringify({ isLocked }),
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    softDeleteOrder(orderId) {
      return request(`/Orders/${orderId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getDeletedOrders(params = {}) {
      return request(`/Orders/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    restoreOrder(orderId) {
      return request(`/Orders/${orderId}/restore`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteOrder(orderId) {
      return request(`/Orders/${orderId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    createOrderItem(payload) {
      return request("/OrderItems", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    hardDeleteOrderItem(id) {
      return request(`/OrderItems/${id}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    hardDeleteOrderItemsByOrder(orderId) {
      return request(`/OrderItems/order/${orderId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getProducts(params = {}) {
      return request(`/Products${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    createProduct(payload) {
      return request("/Products", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    updateProduct(productId, payload) {
      return request(`/Products/${productId}`, {
        body: JSON.stringify(payload),
        method: "PUT",
        token,
        tenantSessionId,
      });
    },

    softDeleteProduct(productId) {
      return request(`/Products/${productId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getDeletedProducts(params = {}) {
      return request(`/Products/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    restoreProduct(productId) {
      return request(`/Products/${productId}/restore`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteProduct(productId) {
      return request(`/Products/${productId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getCompanies(params = {}) {
      return request(`/Companies${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    createCompany(payload) {
      return request("/Companies", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    softDeleteCompany(companyId) {
      return request(`/Companies/${companyId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getDeletedCompanies(params = {}) {
      return request(`/Companies/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    restoreCompany(companyId) {
      return request(`/Companies/${companyId}/restore`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteCompany(companyId) {
      return request(`/Companies/${companyId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getContactsByCompany(companyId, params = {}) {
      return request(`/Contacts/company/${companyId}${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    softDeleteContact(contactId) {
      return request(`/Contacts/${contactId}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getDeletedContacts(params = {}) {
      return request(`/Contacts/deleted${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    restoreContact(contactId) {
      return request(`/Contacts/${contactId}/restore`, {
        method: "PATCH",
        token,
        tenantSessionId,
      });
    },

    hardDeleteContact(contactId) {
      return request(`/Contacts/${contactId}/hard`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getOrdersByCompany(companyId, params = {}) {
      return request(`/Orders/company/${companyId}${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    getNoCallList(params = {}) {
      return request(`/NoCallList${buildSearch(params)}`, { paged: true, token, tenantSessionId });
    },

    getAutomationJobs() {
      return request("/Automation/recurring", { token, tenantSessionId });
    },

    addNoCallListEntry(payload) {
      return request("/NoCallList", {
        body: JSON.stringify(payload),
        method: "POST",
        token,
        tenantSessionId,
      });
    },

    hardDeleteNoCallListEntry(id) {
      return request(`/NoCallList/${id}`, {
        method: "DELETE",
        token,
        tenantSessionId,
      });
    },

    getQuarterlyLeaderboard() {
      return request("/Analytics/leaderboard/quarterly", { token, tenantSessionId });
    },

    getHighestGrossingProducts(params = {}) {
      return request(`/Analytics/highest-grossing-products${buildSearch(params)}`, { token, tenantSessionId });
    },

    getRevenueBySalesRep(params = {}) {
      return request(`/Analytics/revenue/sales-rep${buildSearch(params)}`, { token, tenantSessionId });
    },

    getRevenueBySalesManager(params = {}) {
      return request(`/Analytics/revenue/sales-manager${buildSearch(params)}`, { token, tenantSessionId });
    },

    getRevenueByCompany(params = {}) {
      return request(`/Analytics/revenue/company${buildSearch(params)}`, { token, tenantSessionId });
    },

    getRevenueByIndustry(params = {}) {
      return request(`/Analytics/revenue/industry${buildSearch(params)}`, { token, tenantSessionId });
    },

    getDailyLoggedLeads(params = {}) {
      return request(`/Analytics/leads/daily${buildSearch(params)}`, { token, tenantSessionId });
    },

    getMonthlyLoggedLeads(params = {}) {
      return request(`/Analytics/leads/monthly${buildSearch(params)}`, { token, tenantSessionId });
    },

    getAverageFollowUpsUntilDecision() {
      return request("/Analytics/followups/average-until-decision", { token, tenantSessionId });
    },

    getLastMonthSummary() {
      return request("/Analytics/summary/last-month", { token, tenantSessionId });
    },

    getCommissionPreview(employeeId) {
      return request(`/Analytics/commission-preview/${employeeId}`, { token, tenantSessionId });
    },

    requestActivityReport(employeeId, startDate, endDate, timeZone) {
      return request(
        `/Analytics/activity-report/${employeeId}${buildSearch({ endDate, startDate, timeZone })}`,
        {
          method: "POST",
          token,
          tenantSessionId,
        }
      );
    },

    getActivityReports(params = {}) {
      return request(`/Analytics/activity-report${buildSearch(params)}`, {
        paged: true,
        token,
        tenantSessionId,
      });
    },

    getActivityReport(reportId) {
      return request(`/Analytics/activity-report/${reportId}`, { token, tenantSessionId }).then((result) => ({
        ...result,
        downloadUrl: resolveApiUrl(result.downloadUrl),
      }));
    },

    async downloadActivityReport(reportId) {
      const response = await fetch(`${apiBaseUrl}/Analytics/activity-report/${reportId}/file`, {
        credentials: "include",
        headers: {
          ...(token ? { Authorization: `Bearer ${token}` } : {}),
          ...(tenantSessionId ? { [tenantSessionHeaderName]: tenantSessionId } : {}),
        },
      });

      if (!response.ok) {
        await parseError(response);
      }

      const disposition = response.headers.get("content-disposition") || "";
      const fileName = readContentDispositionFileName(
        disposition,
        `activity-report-${reportId}.csv`
      );
      const blob = await response.blob();

      return { blob, fileName };
    },
  };
}
