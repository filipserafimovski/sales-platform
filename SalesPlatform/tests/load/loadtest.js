import http from 'k6/http';
import { sleep, check } from 'k6';

const BASE_URL = 'http://localhost:5000';

// Read VUs from environment variable
const LEADS_VUS = __ENV.LEADS_VUS || 20;
const NOCALL_VUS = __ENV.NOCALL_VUS || 10;
const REPORT_VUS = __ENV.REPORT_VUS || 10;

export const options = {
  scenarios: {
    leads_read: {
      executor: 'constant-vus',
      vus: Number(LEADS_VUS),
      duration: '2m',
      exec: 'getLeads',
    },
    nocall_read: {
      executor: 'constant-vus',
      vus: Number(NOCALL_VUS),
      duration: '2m',
      exec: 'getNoCallList',
    },
    activity_reports: {
      executor: 'constant-vus',
      vus: Number(REPORT_VUS),
      duration: '2m',
      exec: 'generateActivityReport',
    },
  },
};

export function setup() {
  const loginRes = http.post(`${BASE_URL}/api/auth/login`, JSON.stringify({
    email: 'admin@company.com',
    password: 'Admin123!'
  }), {
    headers: { 'Content-Type': 'application/json' },
  });

  const token = loginRes.json('token');

  return { token };
}

export function getLeads(data) {
  const res = http.get(`${BASE_URL}/api/leads/by-salesrep/1`, {
    headers: {
      Authorization: `Bearer ${data.token}`,
    },
  });

  check(res, {
    'GET /leads/by-salesrep status 200': (r) => r.status === 200,
  });

  sleep(1);
}

export function getNoCallList(data) {
  const res = http.get(`${BASE_URL}/api/nocalllist`, {
    headers: {
      Authorization: `Bearer ${data.token}`,
    },
  });

  check(res, {
    'GET /nocalllist status 200': (r) => r.status === 200,
  });

  sleep(1);
}

export function generateActivityReport(data) {
  const res = http.post(
    `${BASE_URL}/api/analytics/activity-report/1?startDate=2024-01-01&endDate=2025-01-01`,
    null,
    {
      headers: {
        Authorization: `Bearer ${data.token}`,
      },
    }
  );

  check(res, {
    'POST /activity-report status 200': (r) => r.status === 200,
  });

  sleep(2);
}
