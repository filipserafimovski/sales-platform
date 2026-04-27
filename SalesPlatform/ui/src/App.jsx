import {
  ArrowRight,
  BarChart3,
  BriefcaseBusiness,
  Building2,
  ChevronLeft,
  ChevronRight,
  ClipboardList,
  Download,
  LayoutDashboard,
  PhoneOff,
  Plus,
  RefreshCw,
  ShoppingCart,
  Users,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useMemo,
  useState,
  startTransition,
} from "react";
import { Navigate, NavLink, Route, Routes, useLocation, useNavigate } from "react-router-dom";
import {
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  DataShell,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  Input,
  Label,
  SectionHeading,
  SelectField,
  Skeleton,
  Textarea,
} from "./components/ui";
import { PublicAccessPage } from "./components/PublicAccessPage";
import { createApi } from "./lib/api";
import {
  cn,
  compareDueAsc,
  daysAgo,
  decodeJwt,
  endOfDayIso,
  formatDate,
  formatDateTime,
  formatMoney,
  formatRole,
  initials,
  normalizeRole,
  startOfDayIso,
  todayInputValue,
  todayLocalKey,
  toLocalDateKey,
} from "./lib/utils";

const sessionKey = "sales-platform-ui-v2-session";
const workspaceKey = "sales-platform-ui-v2-workspace";

const industries = [
  { label: "Tech", value: 0 },
  { label: "Finance", value: 1 },
  { label: "Healthcare", value: 2 },
  { label: "Retail", value: 3 },
  { label: "Other", value: 4 },
];

const leadStatuses = [
  { label: "Contacted", value: 1 },
  { label: "Qualified", value: 2 },
  { label: "Lost", value: 3 },
  { label: "Won", value: 4 },
];

const followupResults = [
  { label: "Not Ready", value: 0 },
  { label: "Bought", value: 1 },
  { label: "Declined", value: 2 },
];

const reportStatusLabels = {
  0: "Queued",
  1: "Processing",
  2: "Completed",
  3: "Failed",
  Completed: "Completed",
  Failed: "Failed",
  Processing: "Processing",
  Queued: "Queued",
};

const navItems = [
  { icon: LayoutDashboard, label: "Overview", path: "/dashboard" },
  { icon: Users, label: "Team", path: "/team", roles: ["Admin", "SalesManager"] },
  { icon: ClipboardList, label: "Leads", path: "/leads" },
  { icon: BriefcaseBusiness, label: "Follow-Ups", path: "/followups" },
  { icon: ShoppingCart, label: "Orders", path: "/orders" },
  { icon: BarChart3, label: "Products", path: "/products" },
  { icon: Building2, label: "Companies", path: "/companies" },
  { icon: PhoneOff, label: "No-Call List", path: "/nocall" },
  { icon: Download, label: "Reports", path: "/reports" },
];

function loadStoredJson(key, fallback) {
  try {
    const raw = sessionStorage.getItem(key);
    return raw ? JSON.parse(raw) : fallback;
  } catch {
    return fallback;
  }
}

function formatPercent(value) {
  const number = Number(value || 0);
  return `${number % 1 === 0 ? number.toFixed(0) : number.toFixed(1)}%`;
}

function formatMoneyFixed(value) {
  return new Intl.NumberFormat("en-US", {
    currency: "USD",
    maximumFractionDigits: 2,
    minimumFractionDigits: 2,
    style: "currency",
  }).format(Number(value || 0));
}

function getCommissionProgress(commission) {
  const revenue = Number(commission?.totalRevenue || 0);
  const currentThreshold = Number(commission?.currentThreshold || 0);
  const currentRatePercent = Number(commission?.commissionRatePercent || 0);
  const nextThreshold =
    commission?.nextThreshold == null ? null : Number(commission.nextThreshold);
  const nextRatePercent =
    commission?.nextCommissionRatePercent == null
      ? null
      : Number(commission.nextCommissionRatePercent);

  if (nextThreshold == null || nextRatePercent == null) {
    return {
      currentRatePercent,
      nextRatePercent: null,
      nextThreshold: null,
      progressPercent: 100,
      remainingRevenue: 0,
    };
  }

  const span = nextThreshold - currentThreshold;
  const progressed = Math.max(0, revenue - currentThreshold);

  return {
    currentRatePercent,
    nextRatePercent,
    nextThreshold,
    progressPercent: span <= 0 ? 100 : Math.max(0, Math.min(100, (progressed / span) * 100)),
    remainingRevenue: Math.max(0, nextThreshold - revenue),
  };
}

function saveStoredJson(key, value) {
  sessionStorage.setItem(key, JSON.stringify(value));
}

function normalizeEmployee(employee) {
  if (!employee) {
    return null;
  }

  return {
    ...employee,
    role: normalizeRole(employee.role),
  };
}

async function loadAllPagedItems(fetchPage, params = {}, pageSize = 50) {
  const firstPage = await fetchPage({ ...params, page: 1, pageSize });
  const items = [...(firstPage.items || [])];

  for (let page = 2; page <= Number(firstPage.totalPages || 1); page += 1) {
    const nextPage = await fetchPage({ ...params, page, pageSize });
    items.push(...(nextPage.items || []));
  }

  return items;
}

async function loadAllPages(fetchPage, params = {}, pageSize = 50) {
  const items = await loadAllPagedItems(fetchPage, params, pageSize);
  return items.map(normalizeEmployee).filter(Boolean);
}

function compactEmployee(employee) {
  if (!employee) {
    return null;
  }

  return {
    id: employee.id,
    managerId: employee.managerId,
    name: employee.name,
    role: normalizeRole(employee.role),
  };
}

function getLeaderboardRankStyle(rank) {
  return (
    {
      1: {
        badge: "border-amber-300/40 bg-amber-400/15 text-amber-100 shadow-[0_0_30px_rgba(251,191,36,0.15)]",
        row: "border-amber-300/25 bg-amber-400/[0.08]",
      },
      2: {
        badge: "border-cyan-100/55 bg-cyan-100/18 text-cyan-50 shadow-[0_0_34px_rgba(224,242,254,0.18)]",
        row: "border-cyan-100/30 bg-cyan-100/[0.09]",
      },
      3: {
        badge: "border-orange-300/35 bg-orange-500/12 text-orange-100 shadow-[0_0_30px_rgba(249,115,22,0.12)]",
        row: "border-orange-300/20 bg-orange-500/[0.06]",
      },
    }[Number(rank)] || {
      badge: "border-white/8 bg-white/6 text-white",
      row: "border-white/8 bg-white/[0.03]",
    }
  );
}

function formatIndustry(value) {
  return industries.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

function formatLeadStatus(value) {
  return leadStatuses.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

function formatFollowupResult(value) {
  return followupResults.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

function formatReportStatus(value) {
  return reportStatusLabels[value] || String(value || "Unknown");
}

function useToast() {
  const [toast, setToast] = useState(null);

  useEffect(() => {
    if (!toast) {
      return undefined;
    }

    const timeoutId = window.setTimeout(() => setToast(null), 2600);
    return () => window.clearTimeout(timeoutId);
  }, [toast]);

  return {
    toast,
    show(message, tone = "neutral") {
      setToast({ message, tone });
    },
  };
}

function useBootstrap(session, setSession) {
  const api = useMemo(
    () => createApi(session?.token || null, session?.reviewerSessionId || null),
    [session?.reviewerSessionId, session?.token]
  );
  const [refreshTick, setRefreshTick] = useState(0);
  const [state, setState] = useState({
    employeesLoading: false,
    me: null,
    ready: false,
  });

  const sessionToken = session?.token || null;
  const sessionUserId = session?.user?.employeeId || null;
  const sessionDisplayName = session?.displayName || null;

  useEffect(() => {
    if (!sessionToken || !sessionUserId) {
      setState({
        employeesLoading: false,
        me: null,
        ready: false,
      });
      return;
    }

    let active = true;
    setState((current) => ({ ...current, employeesLoading: true }));

    api
      .getMe()
      .then((me) => {
        if (!active) {
          return;
        }

        const normalizedMe = normalizeEmployee(me);
        const nextDisplayName = normalizedMe?.name || sessionDisplayName || `Employee #${sessionUserId}`;

        setState({
          employeesLoading: false,
          me: normalizedMe,
          ready: true,
        });

        setSession((current) => {
          if (!current) {
            return current;
          }

          if (current.displayName === nextDisplayName) {
            return current;
          }

          const next = { ...current, displayName: nextDisplayName };
          saveStoredJson(sessionKey, next);
          return next;
        });
      })
      .catch(() => {
        if (!active) {
          return;
        }

        sessionStorage.removeItem(sessionKey);
        setSession(null);
      });

    return () => {
      active = false;
    };
  }, [
    api,
    refreshTick,
    sessionDisplayName,
    sessionToken,
    sessionUserId,
    setSession,
  ]);

  return {
    api,
    refresh() {
      setRefreshTick((current) => current + 1);
    },
    ...state,
  };
}

function App() {
  const [session, setSession] = useState(() => loadStoredJson(sessionKey, null));
  const [workspace, setWorkspace] = useState(() =>
    loadStoredJson(workspaceKey, { dashboardRange: 30, focusEmployee: null, focusEmployeeId: null })
  );
  const toast = useToast();
  const bootstrap = useBootstrap(session, setSession);

  const context = useMemo(
    () => ({
      ...bootstrap,
      session,
      setSession(next) {
        setSession((current) => {
          const value = typeof next === "function" ? next(current) : next;
          if (value) {
            saveStoredJson(sessionKey, value);
          } else {
            sessionStorage.removeItem(sessionKey);
          }
          return value;
        });
      },
      toast,
      workspace,
      setWorkspace(next) {
        setWorkspace((current) => {
          const value = typeof next === "function" ? next(current) : next;
          saveStoredJson(workspaceKey, value);
          return value;
        });
      },
    }),
    [bootstrap, session, toast, workspace]
  );

  return (
    <>
      <div className="grain" />
      {!session?.token ? (
        <PublicAccessPage context={context} />
      ) : (
        <AuthenticatedApp context={context} />
      )}
      {toast.toast ? (
        <div className="fixed bottom-5 left-1/2 z-[70] -translate-x-1/2">
          <div
            className={cn(
              "rounded-full border px-4 py-2 text-sm shadow-2xl backdrop-blur",
              toast.toast.tone === "danger"
                ? "border-[color:rgba(238,109,94,0.3)] bg-[color:rgba(34,13,15,0.9)] text-[var(--danger)]"
                : "border-white/10 bg-[color:rgba(8,16,29,0.92)] text-white"
            )}
          >
            {toast.toast.message}
          </div>
        </div>
      ) : null}
    </>
  );
}

function LoginPage({ context }) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function onSubmit(event) {
    event.preventDefault();
    setLoading(true);
    setError("");

    try {
      const result = await context.api.login(email, password);
      const token = result?.token || result?.accessToken || result?.jwt;

      if (!token) {
        throw new Error("Login succeeded but no token was returned.");
      }

      const user = decodeJwt(token);

      context.setSession({
        displayName: `Employee #${user.employeeId}`,
        token,
        user: { ...user, role: normalizeRole(user.role) },
      });
      context.setWorkspace({
        dashboardRange: 30,
        focusEmployee: null,
        focusEmployeeId: null,
      });
    } catch (currentError) {
      setError(currentError instanceof Error ? currentError.message : String(currentError));
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="app-shell flex min-h-screen items-center justify-center">
      <div className="grid w-full max-w-6xl gap-6 lg:grid-cols-[1.2fr_0.8fr]">
        <Card className="overflow-hidden">
          <CardContent className="relative p-8 md:p-12">
            <div className="absolute inset-x-0 top-0 h-40 bg-[radial-gradient(circle_at_top_left,rgba(26,105,255,0.25),transparent_60%)]" />
            <div className="relative space-y-10">
              <div className="space-y-4">
                <p className="text-[11px] uppercase tracking-[0.28em] text-[var(--muted-foreground)]">
                  Demo Workspace
                </p>
                <h1 className="max-w-2xl font-['Iowan_Old_Style','Georgia',serif] text-5xl font-semibold leading-none text-white">
                  Sales operations for leads, teams, revenue, and reporting.
                </h1>
                <p className="max-w-2xl text-base text-[var(--muted-foreground)]">
                  Dashboards, team oversight, leads, follow-ups, orders, products, companies,
                  compliance, and reporting in one workspace.
                </p>
              </div>
              <div className="grid gap-4 md:grid-cols-3">
                {[
                  {
                    label: "Overview",
                    text: "Revenue, pipeline, and workload snapshots.",
                  },
                  {
                    label: "Focus",
                    text: "Switch instantly between manager and rep contexts.",
                  },
                  {
                    label: "Reports",
                    text: "Queue and download activity exports.",
                  },
                ].map((item) => (
                  <div
                    key={item.label}
                    className="rounded-[24px] border border-white/8 bg-white/[0.03] p-5"
                  >
                    <p className="mb-2 text-sm font-semibold text-white">{item.label}</p>
                    <p className="text-sm text-[var(--muted-foreground)]">{item.text}</p>
                  </div>
                ))}
              </div>
            </div>
          </CardContent>
        </Card>
        <Card className="overflow-hidden">
          <CardHeader>
            <CardDescription>Access</CardDescription>
            <CardTitle>Enter Workspace</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="space-y-5" onSubmit={onSubmit}>
              <div>
                <Label htmlFor="email">Email</Label>
                <Input
                  id="email"
                  type="email"
                  placeholder="Enter your email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  required
                />
              </div>
              <div>
                <Label htmlFor="password">Password</Label>
                <Input
                  id="password"
                  type="password"
                  placeholder="Enter your password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  required
                />
              </div>
              {error ? (
                <div className="rounded-2xl border border-[color:rgba(238,109,94,0.26)] bg-[color:rgba(34,13,15,0.86)] px-4 py-3 text-sm text-[var(--danger)]">
                  {error}
                </div>
              ) : null}
              <Button className="w-full" type="submit" disabled={loading}>
                {loading ? "Signing in..." : "Open the demo"}
                <ArrowRight className="h-4 w-4" />
              </Button>
            </form>
          </CardContent>
        </Card>
      </div>
    </main>
  );
}

function AuthenticatedApp({ context }) {
  const navigate = useNavigate();
  const location = useLocation();
  const currentRole = normalizeRole(context.session.user.role);
  const currentName =
    context.me?.name ||
    context.session.displayName ||
    `Employee #${context.session.user.employeeId}`;

  const focusedEmployee =
    context.workspace.focusEmployee &&
    Number(context.workspace.focusEmployee.id) === Number(context.workspace.focusEmployeeId)
      ? normalizeEmployee(context.workspace.focusEmployee)
      : null;
  const workspaceEmployee = focusedEmployee || context.me || null;

  function onLogout() {
    context.setSession(null);
    context.setWorkspace({ dashboardRange: 30, focusEmployee: null, focusEmployeeId: null });
    startTransition(() => navigate("/dashboard"));
  }

  return (
    <div className="app-shell">
      <div className="grid min-h-[calc(100vh-40px)] gap-5 lg:grid-cols-[280px_minmax(0,1fr)]">
        <aside className="hidden self-start lg:sticky lg:top-5 lg:block">
          <Card className="overflow-hidden">
            <CardContent className="p-5">
              <div className="mb-6 flex items-center gap-3">
                <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-[var(--accent)] text-lg font-semibold text-white">
                  SP
                </div>
                <div>
                  <p className="text-xs uppercase tracking-[0.28em] text-[var(--muted-foreground)]">
                    Sales Platform
                  </p>
                  <p className="font-['Iowan_Old_Style','Georgia',serif] text-xl font-semibold text-white">
                    Demo UI
                  </p>
                </div>
              </div>
              <nav className="space-y-1">
                {navItems
                  .filter((item) => !item.roles || item.roles.includes(currentRole))
                  .map((item) => {
                    const Icon = item.icon;
                    return (
                      <NavLink
                        key={item.path}
                        to={item.path}
                        className={({ isActive }) =>
                          cn(
                            "flex items-center gap-3 rounded-2xl px-4 py-3 text-sm transition",
                            isActive
                              ? "bg-[var(--accent)] text-white shadow-[0_18px_36px_rgba(26,105,255,0.28)]"
                              : "text-[var(--muted-foreground)] hover:bg-white/5 hover:text-white"
                          )
                        }
                      >
                        <Icon className="h-4 w-4" />
                        <span>{item.label}</span>
                      </NavLink>
                    );
                  })}
              </nav>
              <div className="mt-8 rounded-[24px] border border-white/8 bg-white/[0.03] p-4">
                <p className="mb-2 text-[11px] uppercase tracking-[0.22em] text-[var(--muted-foreground)]">
                  Current role
                </p>
                <p className="text-sm font-medium text-white">{formatRole(currentRole)}</p>
                <p className="mt-2 text-sm text-[var(--muted-foreground)]">Workspace</p>
              </div>
            </CardContent>
          </Card>
        </aside>
        <main className="min-w-0">
          <div className="mb-4 overflow-x-auto rounded-[24px] border border-white/8 bg-[color:rgba(7,15,27,0.9)] px-3 py-3 shadow-[0_20px_60px_rgba(0,0,0,0.24)] lg:hidden">
            <nav className="flex min-w-max items-center gap-2">
              {navItems
                .filter((item) => !item.roles || item.roles.includes(currentRole))
                .map((item) => {
                  const Icon = item.icon;
                  const isActive =
                    item.path === "/dashboard"
                      ? location.pathname === "/" || location.pathname === "/dashboard"
                      : location.pathname.startsWith(item.path);

                  return (
                    <NavLink
                      key={item.path}
                      to={item.path}
                      className={cn(
                        "flex items-center gap-2 rounded-2xl px-3 py-2 text-sm whitespace-nowrap transition",
                        isActive
                          ? "bg-[var(--accent)] text-white shadow-[0_18px_36px_rgba(26,105,255,0.28)]"
                          : "bg-white/[0.03] text-[var(--muted-foreground)] hover:bg-white/[0.06] hover:text-white"
                      )}
                    >
                      <Icon className="h-4 w-4" />
                      <span>{item.label}</span>
                    </NavLink>
                  );
                })}
            </nav>
          </div>
          <div className="mb-5 flex flex-col gap-3 rounded-[24px] border border-white/8 bg-[color:rgba(7,15,27,0.9)] px-4 py-3 shadow-[0_20px_60px_rgba(0,0,0,0.24)] md:flex-row md:items-center md:justify-between md:px-5 md:py-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-white/8 text-sm font-semibold text-white md:h-12 md:w-12">
                {initials(currentName)}
              </div>
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold text-white">{currentName}</p>
                <p className="truncate text-sm text-[var(--muted-foreground)]">
                  {formatRole(currentRole)}
                  {focusedEmployee?.name ? ` · Focus ${focusedEmployee.name}` : ""}
                </p>
              </div>
            </div>
            <div className="flex md:flex-row md:items-center">
              <Button className="w-full md:w-auto" variant="outline" onClick={onLogout}>
                Log out
              </Button>
            </div>
          </div>
          <Routes>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route
              path="/dashboard"
              element={
                <DashboardPage
                  api={context.api}
                  currentRole={currentRole}
                  currentUser={context.session.user}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  toast={context.toast}
                  workspace={context.workspace}
                  setWorkspace={context.setWorkspace}
                />
              }
            />
            <Route
              path="/team"
              element={
                <TeamPage
                  api={context.api}
                  currentRole={currentRole}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route
              path="/leads"
              element={
                <LeadsPage
                  api={context.api}
                  currentRole={currentRole}
                  currentUser={context.session.user}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route
              path="/followups"
              element={
                <FollowUpsPage
                  api={context.api}
                  currentRole={currentRole}
                  currentUser={context.session.user}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route
              path="/orders"
              element={
                <OrdersPage
                  api={context.api}
                  currentRole={currentRole}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route
              path="/products"
              element={<ProductsPage api={context.api} currentRole={currentRole} toast={context.toast} />}
            />
            <Route
              path="/companies"
              element={<CompaniesPage api={context.api} currentRole={currentRole} toast={context.toast} />}
            />
            <Route
              path="/nocall"
              element={<NoCallPage api={context.api} currentRole={currentRole} />}
            />
            <Route
              path="/reports"
              element={
                <ReportsPage
                  api={context.api}
                  currentRole={currentRole}
                  currentUser={context.session.user}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route path="*" element={<Navigate to="/dashboard" replace />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}

function Page({ action, children, description, eyebrow = "Workspace", title }) {
  return (
    <div className="space-y-5">
      <SectionHeading
        action={action}
        description={description}
        eyebrow={eyebrow}
        title={title}
      />
      {children}
    </div>
  );
}

function StatsGrid({ items }) {
  return (
    <div className="flex flex-nowrap gap-3 overflow-x-auto pb-1">
      {items.map((item) => (
        <Card key={item.label} className="min-w-[150px] flex-1">
          <CardContent className="space-y-1 p-3">
            <p className="text-xs uppercase tracking-[0.2em] text-[var(--muted-foreground)]">
              {item.label}
            </p>
            <p className="text-xl font-semibold text-white">{item.value}</p>
            <p className="text-xs text-[var(--muted-foreground)]">{item.meta}</p>
          </CardContent>
        </Card>
      ))}
    </div>
  );
}

function FocusToolbar({ api, currentRole, focusEmployee, setWorkspace }) {
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const deferredSearch = useDeferredValue(search);
  const [state, setState] = useState({ data: null, error: "", loading: false });

  useEffect(() => {
    if (!open || currentRole === "SalesRep") {
      return undefined;
    }

    let active = true;
    setState((current) => ({ ...current, loading: true }));

    api
      .getEmployees({ page, pageSize: 8, search: deferredSearch })
      .then((data) => {
        if (!active) {
          return;
        }

        const items = (data.items || [])
          .map(normalizeEmployee)
          .filter(Boolean)
          .filter((employee) =>
            currentRole === "Admin"
              ? employee.role === "SalesRep" || employee.role === "SalesManager"
              : employee.role === "SalesRep"
          );

        setState({ data: { ...data, items }, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, deferredSearch, open, page]);

  useEffect(() => {
    setPage(1);
  }, [deferredSearch]);

  if (currentRole === "SalesRep") {
    return null;
  }

  function chooseEmployee(employee) {
    setWorkspace((current) => ({
      ...current,
      focusEmployee: compactEmployee(employee),
      focusEmployeeId: employee ? Number(employee.id) : null,
    }));
    setOpen(false);
  }

  return (
    <div className="w-full md:min-w-[220px]">
      <span className="mb-2 block text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
        Focus employee
      </span>
      <Button
        className="h-11 w-full justify-between rounded-2xl border border-white/10 bg-[var(--field)] px-4 text-left font-normal shadow-none"
        type="button"
        variant="outline"
        onClick={() => setOpen(true)}
      >
        <span>{focusEmployee?.name || "My workspace"}</span>
        <span className="text-xs text-[var(--muted-foreground)]">
          {focusEmployee ? formatRole(focusEmployee.role) : "Default"}
        </span>
      </Button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="w-[min(92vw,560px)]">
          <DialogHeader>
            <DialogTitle>Focus employee</DialogTitle>
            <DialogDescription>
              Select the employee context for this workspace.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
            <Input
              autoFocus
              placeholder="Search by name or email"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <button
              className="w-full rounded-2xl border border-white/10 bg-white/[0.03] px-4 py-3 text-left text-sm text-white transition hover:border-white/18 hover:bg-white/[0.06]"
              type="button"
              onClick={() => chooseEmployee(null)}
            >
              My workspace
            </button>
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-48" />}>
              {state.error ? (
                <p className="text-sm text-[var(--danger)]">{state.error}</p>
              ) : state.data?.items?.length ? (
                <div className="space-y-2">
                  {state.data.items.map((employee) => (
                    <button
                      key={employee.id}
                      className="w-full rounded-2xl border border-white/8 bg-white/[0.03] px-4 py-3 text-left transition hover:border-white/18 hover:bg-white/[0.06]"
                      type="button"
                      onClick={() => chooseEmployee(employee)}
                    >
                      <p className="font-medium text-white">{employee.name}</p>
                      <p className="text-sm text-[var(--muted-foreground)]">
                        {formatRole(employee.role)} · {employee.email}
                      </p>
                    </button>
                  ))}
                </div>
              ) : (
                <p className="text-sm text-[var(--muted-foreground)]">
                  No accessible employees matched this search.
                </p>
              )}
            </DataShell>
            <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}

function EmployeeSearchField({
  api,
  allowedRoles,
  currentRole,
  label = "Employee",
  onSelect,
  selectedEmployee,
}) {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const deferredSearch = useDeferredValue(search);
  const [state, setState] = useState({ data: null, error: "", loading: true });

  useEffect(() => {
    if (currentRole === "SalesRep") {
      return undefined;
    }

    let active = true;
    setState((current) => ({ ...current, loading: true }));

    api
      .getEmployees({ page, pageSize: 8, search: deferredSearch })
      .then((data) => {
        if (!active) {
          return;
        }

        const items = (data.items || [])
          .map(normalizeEmployee)
          .filter(Boolean)
          .filter((employee) => allowedRoles.includes(employee.role));

        setState({ data: { ...data, items }, error: "", loading: false });

        if (!selectedEmployee && items.length) {
          onSelect(compactEmployee(items[0]));
        }
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [allowedRoles, api, deferredSearch, onSelect, page, selectedEmployee]);

  useEffect(() => {
    setPage(1);
  }, [deferredSearch]);

  if (currentRole === "SalesRep") {
    return (
      <Field label={label}>
        <Input value={selectedEmployee?.name || ""} readOnly />
      </Field>
    );
  }

  return (
    <Field label={label}>
      <div className="space-y-3">
        <Input
          placeholder="Search by name or email"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
        {selectedEmployee ? (
          <div className="rounded-2xl border border-[color:rgba(26,105,255,0.42)] bg-[color:rgba(26,105,255,0.14)] px-4 py-3 text-sm shadow-[0_16px_34px_rgba(26,105,255,0.16)]">
            <p className="text-[11px] font-medium uppercase tracking-[0.18em] text-[var(--accent-soft)]">
              Selected for report
            </p>
            <p className="mt-1 font-medium text-white">{selectedEmployee.name}</p>
            <p className="text-[var(--accent-soft)]">{formatRole(selectedEmployee.role)}</p>
          </div>
        ) : null}
        <DataShell loading={state.loading} skeleton={<Skeleton className="h-36" />}>
          {state.error ? (
            <p className="text-sm text-[var(--danger)]">{state.error}</p>
          ) : state.data?.items?.length ? (
            <div className="max-h-56 space-y-2 overflow-y-auto pr-1">
              {state.data.items.map((employee) => (
                <button
                  key={employee.id}
                  className="w-full rounded-2xl border border-white/8 bg-white/[0.03] px-4 py-3 text-left transition hover:border-white/18 hover:bg-white/[0.06]"
                  type="button"
                  onClick={() => onSelect(compactEmployee(employee))}
                >
                  <p className="font-medium text-white">{employee.name}</p>
                  <p className="text-sm text-[var(--muted-foreground)]">
                    {formatRole(employee.role)} · {employee.email}
                  </p>
                </button>
              ))}
            </div>
          ) : (
            <p className="text-sm text-[var(--muted-foreground)]">
              No matching employees were returned.
            </p>
          )}
        </DataShell>
        <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
      </div>
    </Field>
  );
}

function EmptyState({ action, description, title }) {
  return (
    <Card>
      <CardContent className="space-y-3 p-8 text-center">
        <p className="font-['Iowan_Old_Style','Georgia',serif] text-2xl font-semibold text-white">
          {title}
        </p>
        <p className="mx-auto max-w-xl text-sm text-[var(--muted-foreground)]">{description}</p>
        {action}
      </CardContent>
    </Card>
  );
}

function Pager({ page, setPage, totalPages, compact = false, className = "" }) {
  if (!totalPages || totalPages <= 1) {
    return null;
  }

  return (
    <div
      className={`flex items-center justify-between rounded-[24px] border border-white/8 bg-white/[0.03] text-sm text-[var(--muted-foreground)] ${
        compact ? "h-11 gap-2 px-3 text-xs" : "px-4 py-3"
      } ${className}`}
    >
      <Button
        variant="ghost"
        size="sm"
        className={compact ? "h-8 px-2" : ""}
        type="button"
        onClick={() => setPage((current) => Math.max(1, current - 1))}
        disabled={page <= 1}
      >
        <ChevronLeft className="h-4 w-4" />
        Previous
      </Button>
      <span className="whitespace-nowrap">
        Page {page} of {totalPages}
      </span>
      <Button
        variant="ghost"
        size="sm"
        className={compact ? "h-8 px-2" : ""}
        type="button"
        onClick={() => setPage((current) => Math.min(totalPages, current + 1))}
        disabled={page >= totalPages}
      >
        Next
        <ChevronRight className="h-4 w-4" />
      </Button>
    </div>
  );
}

function TableCard({ children, description, title, action }) {
  return (
    <Card className="min-w-0">
      <CardHeader>
        <div className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
          <div className="space-y-1">
            <CardTitle>{title}</CardTitle>
            {description ? <CardDescription>{description}</CardDescription> : null}
          </div>
          {action ? <div className="min-w-0 md:shrink-0">{action}</div> : null}
        </div>
      </CardHeader>
      <CardContent className="min-w-0 space-y-4">{children}</CardContent>
    </Card>
  );
}

function RowTable({ columns, rows, template }) {
  const minWidth = `${Math.max(columns.length * 140, 640)}px`;

  return (
    <div className="overflow-x-auto rounded-[24px]">
      <div className="table-grid min-w-full" style={{ minWidth }}>
        <div
          className="table-row table-head"
          style={{ gridTemplateColumns: template || `repeat(${columns.length}, minmax(0, 1fr))` }}
        >
          {columns.map((column) => (
            <div key={column}>{column}</div>
          ))}
        </div>
        {rows.length ? rows : <div className="table-row text-sm text-[var(--muted-foreground)]">No rows returned.</div>}
      </div>
    </div>
  );
}

function StatusBadge({ status }) {
  const label = formatLeadStatus(status);
  const variant =
    label === "Won" ? "success" : label === "Lost" ? "danger" : label === "Qualified" ? "accent" : "neutral";

  return <Badge variant={variant}>{label}</Badge>;
}

function reportBadgeVariant(status) {
  const label = formatReportStatus(status);
  if (label === "Completed") {
    return "success";
  }

  if (label === "Failed") {
    return "danger";
  }

  return "accent";
}

function DashboardPage({
  api,
  currentRole,
  currentUser,
  me,
  focusEmployee,
  toast,
  workspace,
  setWorkspace,
}) {
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [repRevenuePage, setRepRevenuePage] = useState(1);
  const [leadTrendPage, setLeadTrendPage] = useState(1);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    const range = workspace.dashboardRange;
    const startDate = daysAgo(range);
    const endDate = new Date().toISOString();
    const commonRange = { endDate, startDate };
    const scopedEmployeeId =
      currentRole === "SalesRep"
        ? currentUser.employeeId
        : focusEmployee?.id || (currentRole === "SalesManager" ? currentUser.employeeId : null);
    const focusedSalesRepId =
      currentRole === "SalesRep"
        ? currentUser.employeeId
        : focusEmployee?.role === "SalesRep"
          ? focusEmployee.id
          : null;

    async function getManagerRevenueByRep() {
      if (currentRole !== "SalesManager") {
        return [];
      }

      if (focusedSalesRepId) {
        return api.getRevenueBySalesRep({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => []);
      }

      return api
        .getRevenueBySalesRep({ ...commonRange, managerId: currentUser.employeeId })
        .catch(() => []);
    }

    async function getManagerDailyLeads() {
      if (currentRole !== "SalesManager") {
        return [];
      }

      if (focusedSalesRepId) {
        return api.getDailyLoggedLeads({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => []);
      }

      return api
        .getDailyLoggedLeads({ ...commonRange, managerId: currentUser.employeeId })
        .catch(() => []);
    }

    Promise.all([
      api.getOrders({ page: 1, pageSize: 1 }),
      api.getProducts({ page: 1, pageSize: 1 }),
      api.getCompanies({ page: 1, pageSize: 1 }),
      api.getNoCallList({ page: 1, pageSize: 1 }),
      api.getQuarterlyLeaderboard().catch(() => []),
      currentRole === "Admin"
        ? api.getHighestGrossingProducts({ ...commonRange, limit: 8 }).catch(() => [])
        : Promise.resolve([]),
      currentRole === "Admin"
        ? api.getRevenueByCompany(commonRange).catch(() => [])
        : Promise.resolve([]),
      currentRole === "Admin"
        ? api.getRevenueByIndustry(commonRange).catch(() => [])
        : Promise.resolve([]),
      currentRole === "Admin"
        ? api
            .getRevenueBySalesManager(commonRange)
            .catch(() => [])
        : Promise.resolve([]),
      focusedSalesRepId
        ? api.getRevenueBySalesRep({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => [])
        : currentRole === "Admin"
          ? api.getRevenueBySalesRep(commonRange).catch(() => [])
          : currentRole === "SalesManager"
            ? getManagerRevenueByRep()
            : Promise.resolve([]),
      focusedSalesRepId
        ? api.getDailyLoggedLeads({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => [])
        : currentRole === "Admin"
          ? api.getDailyLoggedLeads(commonRange).catch(() => [])
          : currentRole === "SalesManager"
            ? getManagerDailyLeads()
            : Promise.resolve([]),
      currentRole === "Admin" && focusedSalesRepId
        ? api.getMonthlyLoggedLeads({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => [])
        : currentRole === "Admin"
          ? api.getMonthlyLoggedLeads(commonRange).catch(() => [])
          : Promise.resolve([]),
      currentRole === "Admin" ? api.getAverageFollowUpsUntilDecision().catch(() => null) : Promise.resolve(null),
      currentRole === "Admin" ? api.getLastMonthSummary().catch(() => null) : Promise.resolve(null),
      scopedEmployeeId ? api.getCommissionPreview(scopedEmployeeId).catch(() => null) : Promise.resolve(null),
      focusedSalesRepId
        ? api.getLeadsBySalesRep(focusedSalesRepId, { page: 1, pageSize: 1 }).catch(() => null)
        : Promise.resolve(null),
      focusedSalesRepId
        ? api.getPendingFollowUps(focusedSalesRepId, { page: 1, pageSize: 1 }).catch(() => null)
        : Promise.resolve(null),
      focusedSalesRepId || currentRole === "SalesRep"
        ? api
            .getFollowUpsToday({
              employeeId: focusedSalesRepId || currentUser.employeeId,
              page: 1,
              pageSize: 6,
            })
            .catch(() => null)
        : Promise.resolve(null),
    ])
      .then(
        ([
          ordersPage,
          productsPage,
          companiesPage,
          noCallPage,
          leaderboard,
          highestGrossingProducts,
          revenueByCompany,
          revenueByIndustry,
          revenueByManager,
          revenueByRep,
          dailyLeads,
          monthlyLeads,
          averageFollowUps,
          lastMonthSummary,
          commission,
          leadPage,
          pendingPage,
          followupsTodayPage,
        ]) => {
          if (!active) {
            return;
          }

          const dueToday = followupsTodayPage?.items || [];

          setState({
            data: {
              averageFollowUps,
              commission,
              companyTotal: companiesPage.totalCount,
              dailyLeads,
              dueToday,
              focusName:
                focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`,
              highestGrossingProducts,
              lastMonthSummary,
              leadCount:
                leadPage?.totalCount == null
                  ? 0
                  : (leadPage.items || [])
                      .concat([])
                      .length >= 0
                    ? leadPage.totalCount
                    : 0,
              leaderboard: (leaderboard || []).map((entry) => ({
                ...entry,
                employeeRole:
                  entry.employeeRole ||
                  entry.role ||
                  entry.employeeType ||
                  null,
              })),
              monthlyLeads,
              noCallTotal: noCallPage.totalCount,
              orderTotal: ordersPage.totalCount,
              pendingCount: pendingPage?.totalCount || 0,
              productTotal: productsPage.totalCount,
              revenueByCompany,
              revenueByIndustry,
              revenueByManager: (revenueByManager || []).map((row) => ({
                ...row,
                label: row.salesManagerName || `Manager #${row.salesManagerId}`,
              })),
              revenueByRep: (revenueByRep || []).map((row) => ({
                ...row,
                label: row.salesRepName || `Rep #${row.salesRepId}`,
              })),
            },
            error: "",
            loading: false,
          });
        }
      )
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [
    api,
    currentRole,
    currentUser.employeeId,
    focusEmployee,
    me?.name,
    workspace.dashboardRange,
  ]);

  useEffect(() => {
    setRepRevenuePage(1);
    setLeadTrendPage(1);
  }, [focusEmployee?.id, workspace.dashboardRange, currentRole]);

  const commissionProgress = getCommissionProgress(state.data?.commission);

  const stats = state.data
    ? [
        { label: "Orders", value: state.data.orderTotal, meta: "Accessible order book" },
        { label: "Products", value: state.data.productTotal, meta: "Catalog rows available" },
        { label: "Companies", value: state.data.companyTotal, meta: "Accounts in the system" },
        { label: "No-call", value: state.data.noCallTotal, meta: "Protected entries" },
        ...(currentRole === "Admin"
          ? [
              {
                label: "Avg follow-ups",
                value:
                  state.data.averageFollowUps == null
                    ? "—"
                    : Number(state.data.averageFollowUps).toFixed(1),
                meta: "Until decision",
              },
            ]
          : []),
      ]
    : [];
  const isManagerScope =
    currentRole === "SalesManager" || focusEmployee?.role === "SalesManager";

  return (
    <Page
      title="Revenue, pipeline, and team health"
      description={state.data?.focusName || focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
      action={
        <div className="flex flex-col gap-3 md:flex-row md:items-end">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
          <label className="w-full md:min-w-[180px]">
            <span className="mb-2 block text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
              Time window
            </span>
            <SelectField
              value={workspace.dashboardRange}
              onChange={(event) =>
                setWorkspace((current) => ({
                  ...current,
                  dashboardRange: Number(event.target.value),
                }))
              }
            >
              <option value={30}>30 days</option>
              <option value={90}>90 days</option>
              <option value={365}>12 months</option>
            </SelectField>
          </label>
        </div>
      }
    >
      <DataShell
        loading={state.loading}
        skeleton={
          <div className="space-y-5">
            <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
              {Array.from({ length: 4 }).map((_, index) => (
                <Skeleton key={index} className="h-32" />
              ))}
            </div>
            <div className="grid gap-5 xl:grid-cols-[1.2fr_0.8fr]">
              <Skeleton className="h-[420px]" />
              <Skeleton className="h-[420px]" />
            </div>
          </div>
        }
      >
        {state.error ? (
          <EmptyState
            title="Dashboard unavailable"
            description={state.error}
            action={
              <Button onClick={() => setWorkspace((current) => ({ ...current }))} variant="outline">
                Retry
              </Button>
            }
          />
        ) : state.data ? (
          <div className="space-y-5">
            <StatsGrid items={stats} />
            <div className="grid gap-5 xl:grid-cols-[1.15fr_0.85fr]">
              <Card>
                <CardHeader>
                  <CardDescription>Leaderboard</CardDescription>
                  <CardTitle>Quarterly revenue</CardTitle>
                </CardHeader>
                <CardContent className="space-y-3">
                  {(state.data.leaderboard || []).length ? (
                    state.data.leaderboard.map((entry) => {
                      const rankStyle = getLeaderboardRankStyle(entry.rank);

                      return (
                        <div
                          key={`${entry.rank}-${entry.employeeName}`}
                          className={`flex items-center gap-4 rounded-[22px] border px-4 py-3 ${rankStyle.row}`}
                        >
                          <div className={`flex h-11 w-11 items-center justify-center rounded-full border text-sm font-semibold ${rankStyle.badge}`}>
                            #{entry.rank}
                          </div>
                          <div className="min-w-0 flex-1">
                            <p className="truncate font-medium text-white">{entry.employeeName}</p>
                            <p className="truncate text-sm text-[var(--muted-foreground)]">
                              {entry.managerName ? `Managed by ${entry.managerName}` : ""}
                            </p>
                          </div>
                          <div className="text-right text-sm font-semibold text-white">
                            {formatMoneyFixed(entry.revenue)}
                          </div>
                        </div>
                      );
                    })
                  ) : (
                    <p className="text-sm text-[var(--muted-foreground)]">
                      No leaderboard rows returned.
                    </p>
                  )}
                </CardContent>
              </Card>
              <Card>
                <CardHeader>
                  <CardDescription>
                    {currentRole === "SalesRep" ? "My workspace" : "Current scope"}
                  </CardDescription>
                  <CardTitle>
                    {focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
                  </CardTitle>
                </CardHeader>
                <CardContent className="space-y-4">
                  <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
                    <Metric label="Revenue" value={formatMoney(state.data.commission?.totalRevenue || 0)} />
                    <Metric label="Commission" value={formatMoney(state.data.commission?.commission || 0)} />
                    <Metric
                      label="Rate"
                      value={formatPercent(state.data.commission?.commissionRatePercent || 0)}
                    />
                    {!isManagerScope ? <Metric label="Active leads" value={state.data.leadCount} /> : null}
                    {!isManagerScope ? <Metric label="Pending follow-ups" value={state.data.pendingCount} /> : null}
                  </div>
                  <div className="space-y-3 rounded-[24px] border border-white/8 bg-white/[0.03] p-4">
                    <div className="flex items-center justify-between gap-3">
                      <p className="text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
                        Commission progress
                      </p>
                      <span className="text-sm text-[var(--muted-foreground)]">
                        {commissionProgress.nextRatePercent
                          ? `Next tier ${formatPercent(commissionProgress.nextRatePercent)}`
                          : "Top tier reached"}
                      </span>
                    </div>
                    <div className="h-2 overflow-hidden rounded-full bg-white/8">
                      <div
                        className="h-full rounded-full bg-[var(--accent)] transition-[width]"
                        style={{ width: `${commissionProgress.progressPercent}%` }}
                      />
                    </div>
                    <p className="text-sm text-[var(--muted-foreground)]">
                      {commissionProgress.nextThreshold
                        ? `${formatMoney(commissionProgress.remainingRevenue)} to reach ${formatPercent(commissionProgress.nextRatePercent)}`
                        : `Current rate ${formatPercent(commissionProgress.currentRatePercent)} is the highest available tier.`}
                    </p>
                  </div>
                  {!isManagerScope && state.data.dueToday.length ? (
                    <div className="space-y-2 rounded-[24px] border border-white/8 bg-white/[0.03] p-4">
                      <p className="text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
                        Due today
                      </p>
                      {state.data.dueToday.map((item) => (
                        <div key={item.id} className="flex items-start justify-between gap-3">
                          <div>
                            <p className="font-medium text-white">{item.contactName}</p>
                            <p className="text-sm text-[var(--muted-foreground)]">
                              {item.companyName} · {formatDateTime(item.dueAt)}
                            </p>
                          </div>
                          <Badge variant={item.isOverdue ? "danger" : "accent"}>
                            {item.isOverdue ? "Overdue" : "Today"}
                          </Badge>
                        </div>
                      ))}
                    </div>
                  ) : (
                    <p className="text-sm text-[var(--muted-foreground)]">
                      No due-today items returned for the current focus.
                    </p>
                  )}
                </CardContent>
              </Card>
            </div>
            <div className="grid gap-5 lg:grid-cols-2">
              {currentRole === "Admin" || currentRole === "SalesManager" ? (
                <Card>
                  <CardHeader>
                    <CardTitle>Revenue by sales rep</CardTitle>
                  </CardHeader>
                  <CardContent className="space-y-4">
                    <ChartCard
                      title=""
                      description=""
                      items={state.data.revenueByRep.slice((repRevenuePage - 1) * 6, repRevenuePage * 6)}
                      labelKey="label"
                      valueKey="revenue"
                    />
                    <Pager
                      page={repRevenuePage}
                      setPage={setRepRevenuePage}
                      totalPages={Math.max(1, Math.ceil((state.data.revenueByRep.length || 0) / 6))}
                    />
                  </CardContent>
                </Card>
              ) : null}
              {currentRole === "Admin" && state.data.revenueByManager.length ? (
                <ChartCard
                  title="Revenue by sales manager"
                  description=""
                  items={state.data.revenueByManager}
                  labelKey="label"
                  valueKey="revenue"
                />
              ) : null}
              {currentRole === "Admin" && state.data.revenueByCompany.length ? (
                <ChartCard
                  title="Top company revenue"
                  description=""
                  items={state.data.revenueByCompany.slice(0, 8)}
                  labelKey="companyName"
                  valueKey="revenue"
                />
              ) : null}
              {currentRole === "Admin" && state.data.highestGrossingProducts.length ? (
                <ChartCard
                  title="Highest grossing products"
                  description=""
                  items={state.data.highestGrossingProducts}
                  labelKey="productName"
                  valueKey="revenue"
                />
              ) : null}
            </div>
            {(state.data.dailyLeads || []).length ? (
              <div className="grid gap-5 lg:grid-cols-2">
                <TableCard title="Lead trend">
                  <RowTable
                    columns={["Date", "Count"]}
                    template="minmax(0,2fr) minmax(0,1fr)"
                    rows={[...(state.data.dailyLeads || [])]
                      .sort((left, right) => new Date(right.date || 0) - new Date(left.date || 0))
                      .slice((leadTrendPage - 1) * 12, leadTrendPage * 12)
                      .map((row) => (
                      <div
                        key={`${row.date}-${row.count}`}
                        className="table-row"
                        style={{ gridTemplateColumns: "minmax(0,2fr) minmax(0,1fr)" }}
                      >
                        <div className="text-white">{formatDate(row.date)}</div>
                        <div className="text-[var(--muted-foreground)]">{row.count}</div>
                      </div>
                    ))}
                  />
                  <Pager
                    page={leadTrendPage}
                    setPage={setLeadTrendPage}
                    totalPages={Math.max(1, Math.ceil(((state.data.dailyLeads || []).length || 0) / 12))}
                  />
                </TableCard>
                {currentRole === "Admin" && state.data.revenueByIndustry.length ? (
                  <PieChartCard
                    title="Revenue by industry"
                    items={state.data.revenueByIndustry}
                    labelKey="industry"
                    valueKey="revenue"
                  />
                ) : currentRole === "Admin" ? (
                  <ChartCard
                    title="Monthly lead trend"
                    description=""
                    items={state.data.monthlyLeads || []}
                    labelKey="date"
                    valueKey="count"
                  />
                ) : null}
              </div>
            ) : null}
          </div>
        ) : null}
      </DataShell>
    </Page>
  );
}

function TeamPage({
  api,
  currentRole,
  me,
  focusEmployee,
  setWorkspace,
  toast,
}) {
  const [state, setState] = useState({ employees: [], error: "", loading: true });
  const [savingId, setSavingId] = useState(null);
  const [products, setProducts] = useState([]);
  const [assignedProductSelections, setAssignedProductSelections] = useState({});
  const [refreshTick, setRefreshTick] = useState(0);
  const navigate = useNavigate();

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true }));

    loadAllPages(api.getEmployees)
      .then((employees) => {
        if (!active) {
          return;
        }

        setState({ employees, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          employees: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, refreshTick]);

  useEffect(() => {
    if (currentRole === "Admin") {
      loadAllPagedItems(api.getProducts)
        .then((items) => setProducts(items || []))
        .catch(() => setProducts([]));
    }
  }, [api, currentRole]);

  const grouped = useMemo(() => {
    const reps = state.employees.filter((item) => item.role === "SalesRep");
    const managers = state.employees.filter((item) => item.role === "SalesManager");

    if (currentRole === "Admin") {
      const buckets = managers.map((manager) => ({
        manager,
        members: reps.filter((item) => Number(item.managerId) === Number(manager.id)),
      }));
      const managerIds = new Set(managers.map((item) => Number(item.id)));
      const unassigned = reps.filter((item) => !managerIds.has(Number(item.managerId)));

      if (unassigned.length) {
        buckets.push({ manager: null, members: unassigned });
      }

      return buckets;
    }

    return [{ manager: me || null, members: reps }].filter((group) => group.members.length);
  }, [currentRole, me, state.employees]);

  const getSelectedProductId = (member) => {
    if (assignedProductSelections[member.id] != null) {
      return assignedProductSelections[member.id];
    }

    const matchedProduct = products.find((item) => item.name === member.currentProductName);
    return matchedProduct ? String(matchedProduct.id) : "";
  };

  return (
    <Page
      title="Team"
      description="Reporting lines and coverage"
    >
      <DataShell
        loading={state.loading}
        skeleton={<Skeleton className="h-[420px]" />}
      >
        {state.error ? (
          <EmptyState title="Team unavailable" description={state.error} />
        ) : (
        <div className="grid gap-5 xl:grid-cols-[1.2fr_0.8fr]">
          <Card>
            <CardHeader>
              <CardDescription>Team map</CardDescription>
              <CardTitle>Reporting lines</CardTitle>
            </CardHeader>
            <CardContent className="space-y-5">
              {grouped.length ? (
                grouped.map((group, index) => (
                  <div key={group.manager?.id || `unassigned-${index}`} className="space-y-3">
                    <div className="flex flex-col gap-3 rounded-[24px] border border-[color:rgba(26,105,255,0.22)] bg-[color:rgba(26,105,255,0.08)] p-4 md:flex-row md:items-center md:justify-between">
                      <div>
                        <h3 className="text-lg font-medium text-white">
                          {group.manager?.name || "Unassigned"}
                        </h3>
                        <p className="text-sm text-[var(--muted-foreground)]">
                          {group.manager ? "Sales Manager" : "Sales reps without manager mapping"} · {group.members.length} rep(s)
                        </p>
                      </div>
                      {currentRole === "Admin" && group.manager ? (
                        <Button
                          variant="outline"
                          onClick={() => {
                            setWorkspace((current) => ({
                              ...current,
                              focusEmployee: compactEmployee(group.manager),
                              focusEmployeeId: group.manager.id,
                            }));
                            navigate("/dashboard");
                          }}
                        >
                          Focus manager
                        </Button>
                      ) : null}
                    </div>
                    <div className="grid gap-4 md:grid-cols-2">
                      {group.members.map((member) => (
                        <Card key={member.id} className="border-[color:rgba(26,105,255,0.16)] bg-[color:rgba(16,35,67,0.32)]">
                          <CardContent className="space-y-4 p-5">
                            <div className="flex items-center gap-3">
                              <div className="flex h-11 w-11 items-center justify-center rounded-full bg-white/7 text-sm font-semibold text-white">
                                {initials(member.name)}
                              </div>
                              <div>
                                <p className="font-medium text-white">{member.name}</p>
                                <p className="text-sm text-[var(--muted-foreground)]">
                                  {formatRole(member.role)}
                                </p>
                              </div>
                            </div>
                            <div className="space-y-1 text-sm text-[var(--muted-foreground)]">
                              <p>{member.email}</p>
                              <p>
                                Current product:{" "}
                                {products.find(
                                  (item) => String(item.id) === getSelectedProductId(member)
                                )?.name || member.currentProductName || "—"}
                              </p>
                            </div>
                            {currentRole === "Admin" ? (
                              <form
                                className="space-y-3"
                                onSubmit={async (event) => {
                                  event.preventDefault();
                                  const productId = Number(getSelectedProductId(member));
                                  const selectedProduct =
                                    products.find((item) => Number(item.id) === productId) || null;

                                  setSavingId(member.id);
                                  try {
                                    await api.assignEmployeeProduct(member.id, productId);
                                    setAssignedProductSelections((current) => ({
                                      ...current,
                                      [member.id]: selectedProduct ? String(selectedProduct.id) : "",
                                    }));
                                    setRefreshTick((current) => current + 1);
                                    toast.show("Current product updated.");
                                  } catch (error) {
                                    toast.show(
                                      error instanceof Error ? error.message : String(error),
                                      "danger"
                                    );
                                  } finally {
                                    setSavingId(null);
                                  }
                                }}
                              >
                                <div>
                                  <Label>Assigned product</Label>
                                  <SelectField
                                    className="md:max-w-[260px]"
                                    name="productId"
                                    onChange={(event) =>
                                      setAssignedProductSelections((current) => ({
                                        ...current,
                                        [member.id]: event.target.value,
                                      }))
                                    }
                                    title={
                                      products.find(
                                        (item) => String(item.id) === getSelectedProductId(member)
                                      )?.name || member.currentProductName || ""
                                    }
                                    value={getSelectedProductId(member)}
                                  >
                                    {products.map((product) => (
                                      <option key={product.id} value={product.id}>
                                        {product.name}
                                      </option>
                                    ))}
                                  </SelectField>
                                </div>
                                <div className="flex gap-2">
                                  <Button
                                    variant="subtle"
                                    size="sm"
                                    type="submit"
                                    disabled={savingId === member.id}
                                  >
                                    {savingId === member.id ? "Saving..." : "Update"}
                                  </Button>
                                  <Button
                                    size="sm"
                                    onClick={() => {
                                      setWorkspace((current) => ({
                                        ...current,
                                        focusEmployee: compactEmployee(member),
                                        focusEmployeeId: member.id,
                                      }));
                                      navigate("/dashboard");
                                    }}
                                    type="button"
                                  >
                                    Focus
                                  </Button>
                                </div>
                              </form>
                            ) : (
                              <Button
                                size="sm"
                                onClick={() => {
                                  setWorkspace((current) => ({
                                    ...current,
                                    focusEmployee: compactEmployee(member),
                                    focusEmployeeId: member.id,
                                  }));
                                  navigate("/dashboard");
                                }}
                              >
                                Focus
                              </Button>
                            )}
                          </CardContent>
                        </Card>
                      ))}
                    </div>
                  </div>
                ))
              ) : (
                <p className="text-sm text-[var(--muted-foreground)]">
                  No accessible team records were returned.
                </p>
              )}
            </CardContent>
          </Card>
          <Card>
            <CardHeader>
              <CardDescription>Workspace</CardDescription>
              <CardTitle>Team controls</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 text-sm text-[var(--muted-foreground)]">
              <FocusToolbar
                api={api}
                currentRole={currentRole}
                focusEmployee={focusEmployee}
                setWorkspace={setWorkspace}
              />
            </CardContent>
          </Card>
        </div>
        )}
      </DataShell>
    </Page>
  );
}

function requiresRepScope(currentRole, currentUser, scopeEmployee) {
  if (currentRole === "SalesRep") {
    return { employeeId: currentUser.employeeId, valid: true };
  }

  if (scopeEmployee?.role === "SalesRep") {
    return { employeeId: scopeEmployee.id, valid: true };
  }

  return { employeeId: null, valid: false };
}

function LeadsPage({
  api,
  currentRole,
  currentUser,
  me,
  focusEmployee,
  setWorkspace,
  toast,
}) {
  const leadsPageSize = 8;
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const deferredSearch = useDeferredValue(search);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [employeeState, setEmployeeState] = useState({ employees: [], myTeam: [] });
  const [activeLead, setActiveLead] = useState(null);
  const [modal, setModal] = useState(null);
  const scope = requiresRepScope(currentRole, currentUser, focusEmployee);
  const employees = employeeState.employees;
  const myTeam = employeeState.myTeam;
  const repChoices = currentRole === "SalesRep" ? [] : employees.filter((item) => item.role === "SalesRep");

  useEffect(() => {
    let active = true;

    const loader =
      currentRole === "SalesRep"
        ? loadAllPages(api.getMyTeam).then((myTeam) => ({ employees: [], myTeam }))
        : loadAllPages(api.getEmployees).then((employees) => ({ employees, myTeam: [] }));

    loader
      .then((nextState) => {
        if (active) {
          setEmployeeState(nextState);
        }
      })
      .catch(() => {
        if (active) {
          setEmployeeState({ employees: [], myTeam: [] });
        }
      });

    return () => {
      active = false;
    };
  }, [api, currentRole]);

  useEffect(() => {
    setPage(1);
    setActiveLead(null);
  }, [scope.employeeId]);

  useEffect(() => {
    setPage(1);
  }, [deferredSearch]);

  useEffect(() => {
    if (!scope.valid) {
      setState({ data: null, error: "", loading: false });
      return;
    }

    let active = true;
    setState((current) => ({ ...current, error: "", loading: true }));

    api
      .getLeadsBySalesRep(scope.employeeId, {
        page,
        pageSize: leadsPageSize,
        search: deferredSearch.trim() || null,
      })
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState((current) => ({
          ...current,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        }));
      });

    return () => {
      active = false;
    };
  }, [api, deferredSearch, page, scope.employeeId, scope.valid]);

  const activeLeadDetail = activeLead?.detail || null;

  async function openLead(lead) {
    try {
      const [detail, followups, ordersPage] = await Promise.all([
        api.getLeadById(lead.id),
        api.getFollowUpsByLead(lead.id, { page: 1, pageSize: 50 }),
        api.getOrders({ page: 1, pageSize: 1, leadId: lead.id }).catch(() => ({ items: [] })),
      ]);

      const matchedOrder = (ordersPage.items || [])[0] || null;
      const orderItems = matchedOrder ? await api.getOrderItemsByOrder(matchedOrder.id).catch(() => []) : [];

      setActiveLead({
        base: lead,
        detail: {
          ...detail,
          followups: followups.items || [],
          order: matchedOrder,
          orderItems,
        },
      });
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  const items = state.data?.items || [];
  const grouped = ["Contacted", "Qualified", "Won", "Lost"].map((label) => ({
    items: items.filter((lead) => lead.status === label),
    label,
  }));

  const leadOwner =
    (activeLeadDetail?.salesRepName || activeLead?.base?.salesRepName)
      ? [...employees, ...myTeam, me].filter(Boolean).find(
          (item) =>
            item.role === "SalesRep" &&
            item.name === (activeLeadDetail?.salesRepName || activeLead?.base?.salesRepName)
        ) ||
        (focusEmployee?.role === "SalesRep" ? focusEmployee : null) ||
        (currentRole === "SalesRep" ? me : null)
      : focusEmployee?.role === "SalesRep"
        ? focusEmployee
        : currentRole === "SalesRep"
          ? me
          : null;
  const assignableFollowupEmployees = activeLeadDetail
    ? (
        currentRole === "SalesRep"
          ? (myTeam.length ? myTeam.filter((item) => item.role === "SalesRep") : [me].filter(Boolean))
          : employees
      )
        .filter((item) => item.role === "SalesRep")
        .filter((item) =>
          !leadOwner
            ? true
            : leadOwner?.managerId != null
            ? Number(item.managerId) === Number(leadOwner.managerId) || Number(item.id) === Number(leadOwner.id)
            : Number(item.id) === Number(leadOwner?.id)
        )
    : currentRole === "SalesRep"
      ? (myTeam.length ? myTeam.filter((item) => item.role === "SalesRep") : [me].filter(Boolean))
      : repChoices;
  const allowedLeadStatuses = (() => {
    const current =
      leadStatuses.find((item) => item.label === activeLeadDetail?.status)?.value ||
      Number(activeLeadDetail?.status || 1);
    const allowedTransitions = {
      1: [1, 2, 3],
      2: [2, 3, 4],
      3: [3],
      4: [4],
    };

    return leadStatuses.filter((status) => (allowedTransitions[current] || [current]).includes(status.value));
  })();

  return (
    <Page
      title="Lead workspace"
      description={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
    >
      <div className="grid gap-2 xl:grid-cols-4 xl:items-end">
        <div className="xl:col-start-1">
          {scope.valid && (currentRole === "SalesRep" || currentRole === "Admin") ? (
            <Button onClick={() => setModal({ type: "create-lead" })}>
              <Plus className="h-4 w-4" />
              Log lead
            </Button>
          ) : null}
        </div>
        <div className="flex justify-center xl:col-span-2">
          {scope.valid ? (
            <div className="flex w-full max-w-[700px] items-end justify-center gap-3">
              <Input
                className="h-11 w-[460px] text-sm"
                placeholder="Search leads by contact, email, or company"
                value={search}
                onChange={(event) => setSearch(event.target.value)}
              />
              <Pager
                page={page}
                setPage={setPage}
                totalPages={state.data?.totalPages || 1}
                compact
                className="h-11 w-[280px]"
              />
            </div>
          ) : null}
        </div>
        <div className="flex items-center justify-start xl:justify-end xl:col-start-4">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
        </div>
      </div>
      {!scope.valid ? (
        <EmptyState
          title="Choose a sales rep first"
          description="Select a sales rep from the focus employee picker to load the lead workspace."
        />
      ) : state.error ? (
        <EmptyState title="Lead workspace unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <DataShell
            loading={state.loading && !state.data}
            skeleton={
              <div className="space-y-5">
                <div className="kanban-grid">
                  {Array.from({ length: 4 }).map((_, index) => (
                    <Skeleton key={index} className="h-72" />
                  ))}
                </div>
                <Skeleton className="h-[460px]" />
              </div>
            }
          >
            <div className="kanban-grid">
              {grouped.map((column) => (
                <Card key={column.label}>
                  <CardHeader>
                    <div className="flex items-center justify-between">
                      <CardTitle className="text-lg">{column.label}</CardTitle>
                      <Badge variant="neutral">{column.items.length}</Badge>
                    </div>
                  </CardHeader>
                  <CardContent className="space-y-3">
                    {column.items.length ? (
                      column.items.map((lead) => (
                        <button
                          key={lead.id}
                          className="w-full rounded-[24px] border border-white/8 bg-white/[0.03] p-4 text-left transition hover:border-white/16 hover:bg-white/[0.05]"
                          onClick={() => openLead(lead)}
                          type="button"
                        >
                          <div className="mb-3 flex items-center justify-between">
                            <StatusBadge status={leadStatuses.find((item) => item.label === lead.status)?.value || lead.status} />
                            <span className="text-xs text-[var(--muted-foreground)]">
                              {formatDate(lead.createdAt)}
                            </span>
                          </div>
                          <p className="font-medium text-white">{lead.contactName}</p>
                          <p className="text-sm text-[var(--muted-foreground)]">{lead.companyName}</p>
                          <p className="mt-2 text-xs text-[var(--muted-foreground)]">
                            {lead.contactEmail} · {lead.salesRepName}
                          </p>
                          <span className="mt-3 inline-flex rounded-full border border-white/10 px-3 py-1 text-xs font-medium text-white">
                            Details
                          </span>
                        </button>
                      ))
                    ) : (
                      <p className="text-sm text-[var(--muted-foreground)]">
                        No {column.label.toLowerCase()} leads on this page.
                      </p>
                    )}
                  </CardContent>
                </Card>
              ))}
            </div>
          </DataShell>
          <Dialog open={Boolean(activeLeadDetail)} onOpenChange={(open) => !open && setActiveLead(null)}>
            <DialogContent className="max-h-[90vh] !w-[min(94vw,1180px)] overflow-y-auto">
              {activeLeadDetail ? (
                <>
                  <DialogHeader>
                    <DialogDescription>Lead detail</DialogDescription>
                    <DialogTitle>{activeLeadDetail.contactName}</DialogTitle>
                    <DialogDescription>
                      {activeLeadDetail.companyName} · {activeLeadDetail.contactEmail}
                    </DialogDescription>
                  </DialogHeader>
                  <div className="space-y-5">
                    <div className="grid gap-4 lg:grid-cols-[0.9fr_1.1fr]">
                      <Card className="bg-white/[0.03]">
                        <CardContent className="space-y-4 p-5">
                          {currentRole !== "SalesManager" ? (
                            <div>
                            <p className="mb-2 text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
                              Status control
                            </p>
                            <SelectField
                              value={String(
                                leadStatuses.find((item) => item.label === activeLeadDetail.status)?.value || 1
                              )}
                              onChange={async (event) => {
                                try {
                                  await api.updateLeadStatus(activeLeadDetail.id, Number(event.target.value));
                                  toast.show("Lead status updated.");
                                  const refreshed = await api.getLeadsBySalesRep(scope.employeeId, {
                                    page,
                                    pageSize: leadsPageSize,
                                    search: deferredSearch.trim() || null,
                                  });
                                  setState({ data: refreshed, error: "", loading: false });
                                  const updatedLead =
                                    (refreshed.items || []).find((item) => item.id === activeLead.base.id) ||
                                    activeLead.base;
                                  await openLead(updatedLead);
                                } catch (error) {
                                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                                }
                              }}
                            >
                              {allowedLeadStatuses.map((status) => (
                                <option key={status.value} value={status.value}>
                                  {status.label}
                                </option>
                              ))}
                            </SelectField>
                          </div>
                          ) : null}
                          {currentRole !== "SalesManager" && ["Contacted", "Qualified"].includes(activeLeadDetail.status) ? (
                            <Button variant="outline" onClick={() => setModal({ type: "create-followup", leadId: activeLeadDetail.id })}>
                              Schedule follow-up
                            </Button>
                          ) : null}
                          {activeLeadDetail.status === "Won" && !activeLeadDetail.order ? (
                            <Button
                              onClick={async () => {
                                try {
                                  const orderId = await api.createOrder(activeLeadDetail.id);
                                  toast.show("Order created.");
                                  await openLead(activeLead.base);
                                  setModal({ type: "create-order-item", orderId });
                                } catch (error) {
                                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                                }
                              }}
                            >
                              Create order
                            </Button>
                          ) : !activeLeadDetail.order ? (
                            <div className="rounded-[24px] border border-dashed border-white/10 bg-white/[0.02] p-4 text-sm text-[var(--muted-foreground)]">
                              Orders are available only after the lead is marked as won.
                            </div>
                          ) : null}
                          {activeLeadDetail.order ? (
                            <div className="rounded-[24px] border border-white/8 bg-white/[0.03] p-4">
                              <p className="font-medium text-white">Order #{activeLeadDetail.order.id}</p>
                              <p className="text-sm text-[var(--muted-foreground)]">
                                Total {formatMoney(activeLeadDetail.order.totalAmount)}
                              </p>
                              <div className="mt-3 space-y-2 text-sm text-[var(--muted-foreground)]">
                                {activeLeadDetail.orderItems.length ? (
                                  activeLeadDetail.orderItems.map((item) => (
                                    <div key={item.id}>
                                      {item.quantity} × {item.productName || `Product #${item.productId}`} ·{" "}
                                      {formatMoney(item.unitPrice)}
                                      {item.discountPercent ? ` · ${item.discountPercent}% discount` : ""}
                                    </div>
                                  ))
                                ) : (
                                  <div>No order items yet.</div>
                                )}
                              </div>
                              <div className="mt-4">
                                <Button
                                  variant="subtle"
                                  onClick={() =>
                                    setModal({
                                      type: "create-order-item",
                                      orderId: activeLeadDetail.order.id,
                                    })
                                  }
                                >
                                  Add order item
                                </Button>
                              </div>
                            </div>
                          ) : null}
                        </CardContent>
                      </Card>
                      <TableCard
                        title="Follow-up timeline"
                      >
                        {(activeLeadDetail.followups || []).length ? (
                          <div className="space-y-3">
                            {activeLeadDetail.followups.map((followup) => (
                              <div
                                key={followup.id}
                                className="rounded-[24px] border border-white/8 bg-white/[0.03] p-4"
                              >
                                <div className="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
                                  <div>
                                    <p className="font-medium text-white">
                                      {formatDateTime(followup.dueAt)}
                                    </p>
                                    <p className="text-sm text-[var(--muted-foreground)]">
                                      {followup.notes || "No notes"}
                                    </p>
                                    <p className="mt-2 text-xs text-[var(--muted-foreground)]">
                                      {followup.completedAt
                                        ? `Completed ${formatDateTime(followup.completedAt)}`
                                        : "Pending"}
                                    </p>
                                  </div>
                                  <div className="flex gap-2">
                                    {!followup.completedAt && !["Won", "Lost"].includes(activeLeadDetail.status) ? (
                                      <Button
                                        variant="ghost"
                                        size="sm"
                                        onClick={() => setModal({ type: "edit-followup", followup })}
                                      >
                                        Edit
                                      </Button>
                                    ) : null}
                                    {currentRole === "SalesRep" &&
                                    !followup.completedAt &&
                                    !["Won", "Lost"].includes(activeLeadDetail.status) ? (
                                      <Button
                                        variant="ghost"
                                        size="sm"
                                        onClick={() => setModal({ type: "complete-followup", followup })}
                                      >
                                        Complete
                                      </Button>
                                    ) : null}
                                  </div>
                                </div>
                              </div>
                            ))}
                          </div>
                        ) : (
                          <p className="text-sm text-[var(--muted-foreground)]">No follow-ups returned.</p>
                        )}
                      </TableCard>
                    </div>
                  </div>
                </>
              ) : null}
            </DialogContent>
          </Dialog>
        </div>
      )}
      <LeadDialogs
        activeLead={activeLead}
        api={api}
        assignableFollowupEmployees={assignableFollowupEmployees.filter(Boolean)}
        currentRole={currentRole}
        currentUser={currentUser}
        modal={modal}
        repChoices={repChoices}
        scopeEmployee={focusEmployee}
        setModal={setModal}
        toast={toast}
        onRefresh={async () => {
          if (scope.valid) {
            const data = await api.getLeadsBySalesRep(scope.employeeId, {
              page,
              pageSize: leadsPageSize,
              search: deferredSearch.trim() || null,
            });
            setState({ data, error: "", loading: false });
            if (activeLead) {
              await openLead(activeLead.base);
            }
          }
        }}
      />
      <OrderItemDialog
        api={api}
        modal={modal}
        onRefresh={async () => {
          if (!activeLead?.detail?.order?.id) {
            return;
          }

          await openLead(activeLead.base);
        }}
        setModal={setModal}
        toast={toast}
      />
    </Page>
  );
}

function LeadDialogs({
  activeLead,
  api,
  assignableFollowupEmployees,
  currentRole,
  currentUser,
  modal,
  onRefresh,
  repChoices,
  scopeEmployee,
  setModal,
  toast,
}) {
  const [saving, setSaving] = useState(false);

  const leadInitialRepId =
    currentRole === "SalesRep"
      ? currentUser.employeeId
      : scopeEmployee?.role === "SalesRep"
        ? scopeEmployee.id
        : repChoices[0]?.id || "";

  return (
    <>
      <Dialog open={modal?.type === "create-lead"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Log lead</DialogTitle>
            <DialogDescription>
              Lead creation keeps contact reuse and immediate follow-up scheduling in the backend.
            </DialogDescription>
          </DialogHeader>
          <form
            className="grid gap-4 md:grid-cols-2"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              setSaving(true);
              try {
                await api.createLead({
                  companyIndustry: Number(formData.get("companyIndustry")),
                  companyName: formData.get("companyName"),
                  email: formData.get("email"),
                  initialFollowUpDueAt: new Date(formData.get("initialFollowUpDueAt")).toISOString(),
                  initialFollowUpNotes: formData.get("initialFollowUpNotes") || null,
                  name: formData.get("name"),
                  phone: formData.get("phone") || null,
                  salesRepId: formData.get("salesRepId") ? Number(formData.get("salesRepId")) : null,
                  status: Number(formData.get("status")),
                });
                setModal(null);
                toast.show("Lead created.");
                await onRefresh();
              } catch (error) {
                toast.show(error instanceof Error ? error.message : String(error), "danger");
              } finally {
                setSaving(false);
              }
            }}
          >
            <Field label="Contact name">
              <Input name="name" required />
            </Field>
            <Field label="Email">
              <Input name="email" type="email" required />
            </Field>
            <Field label="Phone">
              <Input name="phone" />
            </Field>
            <Field label="Company name">
              <Input name="companyName" required />
            </Field>
            <Field label="Industry">
              <SelectField defaultValue={0} name="companyIndustry">
                {industries.map((industry) => (
                  <option key={industry.value} value={industry.value}>
                    {industry.label}
                  </option>
                ))}
              </SelectField>
            </Field>
            <Field label="Initial status">
              <SelectField defaultValue={1} name="status">
                {leadStatuses.map((status) => (
                  <option key={status.value} value={status.value}>
                    {status.label}
                  </option>
                ))}
              </SelectField>
            </Field>
            <Field className="md:col-span-2" label="Initial follow-up due at">
              <Input
                name="initialFollowUpDueAt"
                required
                type="datetime-local"
                defaultValue={`${todayInputValue()}T10:00`}
              />
            </Field>
            <Field className="md:col-span-2" label="Initial follow-up notes">
              <Textarea name="initialFollowUpNotes" />
            </Field>
            {currentRole === "Admin" ? (
              <Field className="md:col-span-2" label="Assigned sales rep">
                <SelectField defaultValue={leadInitialRepId} name="salesRepId">
                  {repChoices.map((rep) => (
                    <option key={rep.id} value={rep.id}>
                      {rep.name}
                    </option>
                  ))}
                </SelectField>
              </Field>
            ) : null}
            <div className="flex justify-end gap-3 md:col-span-2">
              <Button variant="ghost" type="button" onClick={() => setModal(null)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? "Creating..." : "Create lead"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
      <FollowupDialogs
        activeLead={activeLead}
        api={api}
        assignableEmployees={assignableFollowupEmployees}
        modal={modal}
        onRefresh={onRefresh}
        setModal={setModal}
        toast={toast}
      />
    </>
  );
}

function FollowupDialogs({
  activeLead,
  api,
  assignableEmployees,
  eligibleLeads = [],
  modal,
  onRefresh,
  setModal,
  toast,
}) {
  const [saving, setSaving] = useState(false);

  const followup = modal?.followup || null;
  const completionResult = Number(modal?.result ?? 0);

  return (
    <>
      <Dialog open={modal?.type === "create-followup"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Schedule follow-up</DialogTitle>
            <DialogDescription>
              Follow-ups can be assigned to the lead owner or a teammate under the same manager.
            </DialogDescription>
          </DialogHeader>
          <form
            className="space-y-4"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              setSaving(true);
              try {
                const leadId = Number(
                  modal.leadId || activeLead?.detail?.id || formData.get("leadId")
                );
                await api.createFollowUp({
                  assignedTo: Number(formData.get("assignedTo")),
                  dueAt: new Date(formData.get("dueAt")).toISOString(),
                  leadId,
                  notes: formData.get("notes") || null,
                });
                setModal(null);
                toast.show("Follow-up scheduled.");
                await onRefresh();
              } catch (error) {
                toast.show(error instanceof Error ? error.message : String(error), "danger");
              } finally {
                setSaving(false);
              }
            }}
          >
            {!modal?.leadId && !activeLead?.detail?.id ? (
              <Field label="Lead">
                <SelectField defaultValue={eligibleLeads[0]?.id || ""} name="leadId">
                  {eligibleLeads.map((lead) => (
                    <option key={lead.id} value={lead.id}>
                      {lead.contactName} · {lead.companyName}
                    </option>
                  ))}
                </SelectField>
              </Field>
            ) : null}
            <Field label="Assignee">
              <SelectField defaultValue={assignableEmployees[0]?.id || ""} name="assignedTo">
                {assignableEmployees.map((employee) => (
                  <option key={employee.id} value={employee.id}>
                    {employee.name}
                  </option>
                ))}
              </SelectField>
            </Field>
            <Field label="Due at">
              <Input name="dueAt" type="datetime-local" defaultValue={`${todayInputValue()}T10:00`} required />
            </Field>
            <Field label="Notes">
              <Textarea name="notes" />
            </Field>
            <div className="flex justify-end gap-3">
              <Button variant="ghost" type="button" onClick={() => setModal(null)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? "Saving..." : "Create follow-up"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
      <Dialog open={modal?.type === "edit-followup"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Edit follow-up</DialogTitle>
            <DialogDescription>Only due date and notes are edited here.</DialogDescription>
          </DialogHeader>
          {followup ? (
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const formData = new FormData(event.currentTarget);
                setSaving(true);
                try {
                  await api.updateFollowUp(followup.id, {
                    dueAt: new Date(formData.get("dueAt")).toISOString(),
                    notes: formData.get("notes") || null,
                  });
                  setModal(null);
                  toast.show("Follow-up updated.");
                  await onRefresh();
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Due at">
                <Input
                  defaultValue={toDatetimeLocal(followup.dueAt)}
                  name="dueAt"
                  required
                  type="datetime-local"
                />
              </Field>
              <Field label="Notes">
                <Textarea defaultValue={followup.notes || ""} name="notes" />
              </Field>
              <div className="flex justify-end gap-3">
                <Button variant="ghost" type="button" onClick={() => setModal(null)}>
                  Cancel
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Saving..." : "Save changes"}
                </Button>
              </div>
            </form>
          ) : null}
        </DialogContent>
      </Dialog>
      <Dialog open={modal?.type === "complete-followup"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Complete follow-up</DialogTitle>
            <DialogDescription>
              The completion result still drives lead progression on the backend. Choosing Bought will automatically create an order for the won lead.
            </DialogDescription>
          </DialogHeader>
          {followup ? (
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const formData = new FormData(event.currentTarget);
                const result = Number(formData.get("result"));
                const newDue = formData.get("newFollowUpDueAt");
                setSaving(true);
                try {
                  await api.completeFollowUp(followup.id, {
                    completedAt: new Date(formData.get("completedAt")).toISOString(),
                    newFollowUpDueAt: result === 0 && newDue ? new Date(newDue).toISOString() : null,
                    newFollowUpNotes: result === 0 ? formData.get("newFollowUpNotes") || null : null,
                    result,
                  });
                  setModal(null);
                  await onRefresh();
                  toast.show(
                    result === 1
                      ? "Follow-up completed. The lead was won and an order was created."
                      : "Follow-up completed."
                  );
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Completed at">
                <Input
                  defaultValue={toDatetimeLocal(new Date().toISOString())}
                  name="completedAt"
                  required
                  type="datetime-local"
                />
              </Field>
              <Field label="Result">
                <SelectField
                  value={String(completionResult)}
                  name="result"
                  onChange={(event) =>
                    setModal((current) => ({
                      ...current,
                      result: Number(event.target.value),
                    }))
                  }
                >
                  {followupResults.map((result) => (
                    <option key={result.value} value={result.value}>
                      {result.label}
                    </option>
                  ))}
                </SelectField>
              </Field>
              {completionResult === 0 ? (
                <>
                  <Field label="Next follow-up due at">
                    <Input name="newFollowUpDueAt" type="datetime-local" />
                  </Field>
                  <Field label="Next follow-up notes">
                    <Textarea name="newFollowUpNotes" />
                  </Field>
                </>
              ) : null}
              <div className="flex justify-end gap-3">
                <Button variant="ghost" type="button" onClick={() => setModal(null)}>
                  Cancel
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Saving..." : "Complete follow-up"}
                </Button>
              </div>
            </form>
          ) : null}
        </DialogContent>
      </Dialog>
    </>
  );
}

function FollowUpsPage({
  api,
  currentRole,
  currentUser,
  me,
  focusEmployee,
  setWorkspace,
  toast,
}) {
  const [pendingPage, setPendingPage] = useState(1);
  const [todayPage, setTodayPage] = useState(1);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [modal, setModal] = useState(null);
  const [eligibleLeads, setEligibleLeads] = useState([]);
  const [myTeam, setMyTeam] = useState([]);
  const scope = requiresRepScope(currentRole, currentUser, focusEmployee);

  useEffect(() => {
    if (currentRole !== "SalesRep") {
      setMyTeam([]);
      return undefined;
    }

    let active = true;
    loadAllPages(api.getMyTeam)
      .then((items) => {
        if (active) {
          setMyTeam(items);
        }
      })
      .catch(() => {
        if (active) {
          setMyTeam([]);
        }
      });

    return () => {
      active = false;
    };
  }, [api, currentRole]);

  useEffect(() => {
    setPendingPage(1);
    setTodayPage(1);
  }, [scope.employeeId]);

  useEffect(() => {
    if (!scope.valid) {
      setEligibleLeads([]);
      return;
    }

    loadAllPagedItems((params) =>
      api.getLeadsBySalesRep(scope.employeeId || currentUser.employeeId, params)
    )
      .then((result) =>
        setEligibleLeads(
          result.filter(
            (item) => item.status === "Contacted" || item.status === "Qualified"
          )
        )
      )
      .catch(() => setEligibleLeads([]));
  }, [api, currentUser.employeeId, scope.employeeId, scope.valid]);

  useEffect(() => {
    if (!scope.valid && currentRole !== "SalesRep") {
      setState({ data: null, error: "", loading: false });
      return;
    }

    let active = true;
    setState({ data: null, error: "", loading: true });

    const pendingPromise = api.getPendingFollowUps(scope.employeeId || currentUser.employeeId, {
      excludeDueToday: true,
      page: pendingPage,
      pageSize: 12,
    });
    const todayPromise = api.getFollowUpsToday({
      employeeId: scope.employeeId || currentUser.employeeId,
      page: todayPage,
      pageSize: 8,
    });

    Promise.all([pendingPromise, todayPromise])
      .then(([pending, today]) => {
        if (!active) {
          return;
        }

        const pendingItems = [...(pending.items || [])].sort(compareDueAsc);
        setState({
          data: {
            pending,
            today,
          },
          error: "",
          loading: false,
        });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, currentUser.employeeId, pendingPage, scope.employeeId, scope.valid, todayPage]);

  const assignableEmployees = myTeam.length ? myTeam.filter((item) => item.role === "SalesRep") : [me].filter(Boolean);

  return (
    <Page
      title="Follow-up command center"
      description={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
      action={
        <div className="flex flex-col gap-3 md:flex-row md:items-end">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
          {currentRole === "SalesRep" ? (
            <Button onClick={() => setModal({ type: "create-followup", leadId: null })}>
              <Plus className="h-4 w-4" />
              New follow-up
            </Button>
          ) : null}
        </div>
      }
    >
      {!scope.valid && currentRole !== "SalesRep" ? (
        <EmptyState
          title="Choose a sales rep first"
          description="Select a sales rep from the focus employee picker to load this queue."
        />
      ) : state.error ? (
        <EmptyState title="Follow-up workspace unavailable" description={state.error} />
      ) : (
        <div className="grid gap-5 xl:grid-cols-2">
          <TableCard title="Due today" description="Calls and callbacks that should not be missed.">
            <DataShell
              loading={state.loading}
              skeleton={<Skeleton className="h-[360px]" />}
            >
              <RowTable
                columns={["Contact", "Company", "Lead owner", "Due", "Status", "Actions"]}
                template="1fr 0.92fr 0.82fr 0.98fr 0.56fr 0.96fr"
                rows={(state.data?.today.items || []).map((item) => (
                  <div
                    key={item.id}
                    className="table-row"
                    style={{ gridTemplateColumns: "1fr 0.92fr 0.82fr 0.98fr 0.56fr 0.96fr" }}
                  >
                    <div className="text-white">{item.contactName}</div>
                    <div className="text-[var(--muted-foreground)]">{item.companyName}</div>
                    <div className="text-[var(--muted-foreground)]">{item.leadOwnerName}</div>
                    <div className="text-[var(--muted-foreground)]">{formatDateTime(item.dueAt)}</div>
                    <div>
                      <Badge variant={item.isOverdue ? "danger" : "accent"}>
                        {item.isOverdue ? "Overdue" : "Today"}
                      </Badge>
                    </div>
                    <div className="flex gap-2">
                      <Button
                        size="sm"
                        variant="ghost"
                        onClick={() => setModal({ type: "edit-followup", followup: item })}
                      >
                        Edit
                      </Button>
                      {currentRole === "SalesRep" ? (
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => setModal({ type: "complete-followup", followup: item })}
                        >
                          Complete
                        </Button>
                      ) : null}
                    </div>
                  </div>
                ))}
              />
              <Pager page={todayPage} setPage={setTodayPage} totalPages={state.data?.today.totalPages || 1} />
            </DataShell>
          </TableCard>
          <TableCard title="Pending queue" description="Upcoming and overdue outreach for the current scope.">
            <DataShell
              loading={state.loading}
              skeleton={<Skeleton className="h-[360px]" />}
            >
              <RowTable
                columns={["Contact", "Company", "Lead owner", "Due", "Status", "Actions"]}
                template="1.05fr 0.95fr 0.9fr 1.1fr 0.6fr 0.9fr"
                rows={(state.data?.pending.items || []).map((item) => (
                  <div
                    key={item.id}
                    className="table-row"
                    style={{ gridTemplateColumns: "1.05fr 0.95fr 0.9fr 1.1fr 0.6fr 0.9fr" }}
                  >
                    <div className="text-white">{item.contactName}</div>
                    <div className="text-[var(--muted-foreground)]">{item.companyName}</div>
                    <div className="text-[var(--muted-foreground)]">{item.leadOwnerName}</div>
                    <div className="text-[var(--muted-foreground)]">{formatDateTime(item.dueAt)}</div>
                    <div>
                      <Badge variant={item.isOverdue ? "danger" : "accent"}>
                        {item.isOverdue ? "Overdue" : "Pending"}
                      </Badge>
                    </div>
                    <div className="flex gap-2">
                      <Button
                        size="sm"
                        variant="ghost"
                        onClick={() => setModal({ type: "edit-followup", followup: item })}
                      >
                        Edit
                      </Button>
                      {currentRole === "SalesRep" && !item.completedAt ? (
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => setModal({ type: "complete-followup", followup: item })}
                        >
                          Complete
                        </Button>
                      ) : null}
                    </div>
                  </div>
                ))}
              />
              <Pager page={pendingPage} setPage={setPendingPage} totalPages={state.data?.pending.totalPages || 1} />
            </DataShell>
          </TableCard>
        </div>
      )}
      <FollowupDialogs
        api={api}
        assignableEmployees={assignableEmployees}
        eligibleLeads={eligibleLeads}
        modal={modal}
        onRefresh={async () => {
          const pending = await api.getPendingFollowUps(scope.employeeId || currentUser.employeeId, {
            excludeDueToday: true,
            page: pendingPage,
            pageSize: 12,
          });
          const today = await api.getFollowUpsToday({
            employeeId: scope.employeeId || currentUser.employeeId,
            page: todayPage,
            pageSize: 8,
          });

          setState({
            data: {
              pending,
              today,
            },
            error: "",
            loading: false,
          });
        }}
        setModal={setModal}
        toast={toast}
      />
    </Page>
  );
}

function OrdersPage({ api, currentRole, me, focusEmployee, setWorkspace, toast }) {
  const [page, setPage] = useState(1);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [activeOrder, setActiveOrder] = useState(null);
  const [modal, setModal] = useState(null);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    const query =
      focusEmployee?.role === "SalesRep"
        ? { page, pageSize: 12, salesRepId: focusEmployee.id }
        : focusEmployee?.role === "SalesManager"
          ? { page, pageSize: 12, managerId: focusEmployee.id }
          : { page, pageSize: 12 };

    api
      .getOrders(query)
      .then((data) => {
        if (!active) {
          return;
        }

        setState({
          data,
          error: "",
          loading: false,
        });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, focusEmployee, page]);

  async function openOrder(order) {
    try {
      const [detail, items] = await Promise.all([
        api.getOrderById(order.id),
        api.getOrderItemsByOrder(order.id),
      ]);
      setActiveOrder({ detail, items, summary: order });
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  return (
    <Page
      title="Orders and revenue"
      description={focusEmployee?.name || "Accessible order history"}
      action={
        <FocusToolbar
          api={api}
          currentRole={currentRole}
          focusEmployee={focusEmployee}
          setWorkspace={setWorkspace}
        />
      }
    >
      {state.error ? (
        <EmptyState title="Orders unavailable" description={state.error} />
      ) : (
        <TableCard title="Order book">
          <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <RowTable
              columns={["Order", "Lead", "Sales rep", "Total", "Created", "Actions"]}
              template="0.7fr 1.2fr 1fr 0.9fr 0.8fr 0.7fr"
              rows={(state.data?.items || []).map((order) => (
                <div
                  key={order.id}
                  className="table-row"
                  style={{ gridTemplateColumns: "0.7fr 1.2fr 1fr 0.9fr 0.8fr 0.7fr" }}
                >
                  <div className="font-medium text-white">#{order.id}</div>
                  <div>
                    <p className="font-medium text-white">{order.leadName}</p>
                    <p className="text-sm text-[var(--muted-foreground)]">{order.leadEmail}</p>
                  </div>
                  <div className="text-[var(--muted-foreground)]">{order.salesRepName}</div>
                  <div className="text-white">{formatMoneyFixed(order.totalAmount)}</div>
                  <div className="text-[var(--muted-foreground)]">{formatDate(order.createdAt)}</div>
                  <div>
                    <Button variant="ghost" size="sm" onClick={() => openOrder(order)}>
                      Details
                    </Button>
                  </div>
                </div>
              ))}
            />
            <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
          </DataShell>
        </TableCard>
      )}
      <Dialog open={Boolean(activeOrder)} onOpenChange={(open) => !open && setActiveOrder(null)}>
        <DialogContent className="max-h-[90vh] !w-[min(94vw,980px)] overflow-y-auto">
          {activeOrder ? (
            <>
              <DialogHeader>
                <DialogDescription>Order detail</DialogDescription>
                <DialogTitle>Order #{activeOrder.summary.id}</DialogTitle>
                <DialogDescription>
                  {activeOrder.summary.leadName} · {activeOrder.summary.salesRepName}
                </DialogDescription>
              </DialogHeader>
              <div className="grid gap-5 lg:grid-cols-[0.8fr_1.2fr]">
                <Card className="bg-white/[0.03]">
                  <CardContent className="space-y-3 p-5 text-sm text-[var(--muted-foreground)]">
                    <p>Total: <span className="text-white">{formatMoney(activeOrder.summary.totalAmount)}</span></p>
                    <p>Created: {formatDateTime(activeOrder.summary.createdAt)}</p>
                    <p>Lead email: {activeOrder.summary.leadEmail}</p>
                  </CardContent>
                </Card>
                <TableCard
                  title="Order items"
                  action={
                    <Button onClick={() => setModal({ type: "create-order-item", orderId: activeOrder.summary.id })}>
                      <Plus className="h-4 w-4" />
                      Add line item
                    </Button>
                  }
                >
                  {activeOrder.items.length ? (
                    <div className="space-y-3">
                      {activeOrder.items.map((item) => (
                        <div
                          key={item.id}
                          className="rounded-[22px] border border-white/8 bg-white/[0.03] p-4"
                        >
                          <p className="font-medium text-white">
                            {item.quantity} × {item.productName || `Product #${item.productId}`}
                          </p>
                          <p className="text-sm text-[var(--muted-foreground)]">
                            {formatMoney(item.unitPrice)} each
                            {item.discountPercent ? ` · ${item.discountPercent}% discount` : ""}
                          </p>
                        </div>
                      ))}
                    </div>
                  ) : (
                    <p className="text-sm text-[var(--muted-foreground)]">No line items returned.</p>
                  )}
                </TableCard>
              </div>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
      <OrderItemDialog
        api={api}
        modal={modal}
        onRefresh={async () => {
          if (!activeOrder) {
            return;
          }

          const [detail, items] = await Promise.all([
            api.getOrderById(activeOrder.summary.id),
            api.getOrderItemsByOrder(activeOrder.summary.id),
          ]);
          setState((current) => ({
            ...current,
            data: current.data
              ? {
                  ...current.data,
                  items: (current.data.items || []).map((order) =>
                    order.id === detail.id ? { ...order, ...detail } : order
                  ),
                }
              : current.data,
          }));
          setActiveOrder((current) =>
            current
              ? {
                  ...current,
                  detail,
                  items,
                  summary: {
                    ...current.summary,
                    ...detail,
                  },
                }
              : current
          );
        }}
        setModal={setModal}
        toast={toast}
      />
    </Page>
  );
}

function OrderItemDialog({ api, modal, onRefresh, setModal, toast }) {
  const [products, setProducts] = useState([]);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (modal?.type !== "create-order-item") {
      return;
    }

    loadAllPagedItems(api.getProducts)
      .then((items) => setProducts(items || []))
      .catch(() => setProducts([]));
  }, [api, modal]);

  return (
    <Dialog open={modal?.type === "create-order-item"} onOpenChange={(open) => !open && setModal(null)}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Add order item</DialogTitle>
          <DialogDescription>
            Discount limits are still enforced by the backend based on quantity.
          </DialogDescription>
        </DialogHeader>
        <form
          className="space-y-4"
          onSubmit={async (event) => {
            event.preventDefault();
            const formData = new FormData(event.currentTarget);
            setSaving(true);
            try {
              await api.createOrderItem({
                discountPercent: Number(formData.get("discountPercent")),
                orderId: Number(modal.orderId),
                productId: Number(formData.get("productId")),
                quantity: Number(formData.get("quantity")),
              });
              setModal(null);
              toast.show("Order item added.");
              await onRefresh();
            } catch (error) {
              toast.show(error instanceof Error ? error.message : String(error), "danger");
            } finally {
              setSaving(false);
            }
          }}
        >
          <Field label="Product">
            <SelectField name="productId" defaultValue={products[0]?.id || ""}>
              {products.map((product) => (
                <option key={product.id} value={product.id}>
                  {product.name}
                </option>
              ))}
            </SelectField>
          </Field>
          <Field label="Quantity">
            <Input defaultValue={1} min={1} name="quantity" type="number" />
          </Field>
          <Field label="Discount percent">
            <Input defaultValue={0} min={0} name="discountPercent" type="number" />
          </Field>
          <div className="flex justify-end gap-3">
            <Button variant="ghost" type="button" onClick={() => setModal(null)}>
              Cancel
            </Button>
            <Button type="submit" disabled={saving}>
              {saving ? "Saving..." : "Add item"}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

function ProductsPage({ api, currentRole, toast }) {
  const [page, setPage] = useState(1);
  const [state, setState] = useState({ data: null, top: [], error: "", loading: true });
  const [modal, setModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [editingProduct, setEditingProduct] = useState(null);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true, error: "" }));

    Promise.all([
      api.getProducts({ page, pageSize: 12 }),
      currentRole === "Admin" ? api.getHighestGrossingProducts({ limit: 8 }).catch(() => []) : Promise.resolve([]),
    ])
      .then(([data, top]) => {
        if (!active) {
          return;
        }

        setState({ data, top, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          top: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, page]);

  return (
    <Page
      title="Product catalog"
      description="Catalog and pricing"
      action={
        currentRole === "Admin" ? (
          <Button onClick={() => setModal(true)}>
            <Plus className="h-4 w-4" />
            Create product
          </Button>
        ) : null
      }
    >
      {state.error ? (
        <EmptyState title="Products unavailable" description={state.error} />
      ) : (
        <div className="grid gap-5 xl:grid-cols-[1.15fr_0.85fr]">
          <TableCard title="Catalog">
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <RowTable
                columns={currentRole === "Admin" ? ["Product", "Description", "Price", "Created", "Actions"] : ["Product", "Description", "Price", "Created"]}
                template={currentRole === "Admin" ? "1fr 1.3fr 0.7fr 0.7fr 0.7fr" : "1fr 1.3fr 0.7fr 0.7fr"}
                rows={(state.data?.items || []).map((product) => (
                  <div
                    key={product.id}
                    className="table-row"
                    style={{ gridTemplateColumns: currentRole === "Admin" ? "1fr 1.3fr 0.7fr 0.7fr 0.7fr" : "1fr 1.3fr 0.7fr 0.7fr" }}
                  >
                    <div className="font-medium text-white">{product.name}</div>
                    <div className="text-[var(--muted-foreground)]">{product.description || "—"}</div>
                    <div className="text-white">{formatMoney(product.price)}</div>
                    <div className="text-[var(--muted-foreground)]">{formatDate(product.createdAt)}</div>
                    {currentRole === "Admin" ? (
                      <div>
                        <Button size="sm" variant="ghost" onClick={() => setEditingProduct(product)}>
                          Edit
                        </Button>
                      </div>
                    ) : null}
                  </div>
                ))}
              />
              <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
            </DataShell>
          </TableCard>
          {currentRole === "Admin" ? (
              <ChartCard
                title="Highest grossing products"
                description=""
                items={state.top}
                labelKey="productName"
                valueKey="revenue"
            />
          ) : null}
        </div>
      )}
      <Dialog open={modal} onOpenChange={setModal}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Create product</DialogTitle>
            <DialogDescription>Admin-only catalog creation.</DialogDescription>
          </DialogHeader>
          <form
            className="space-y-4"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              setSaving(true);
              try {
                await api.createProduct({
                  description: formData.get("description") || null,
                  name: formData.get("name"),
                  price: Number(formData.get("price")),
                });
                setModal(false);
                toast.show("Product created.");
                const data = await api.getProducts({ page, pageSize: 12 });
                const top = currentRole === "Admin" ? await api.getHighestGrossingProducts({ limit: 8 }).catch(() => []) : [];
                setState({ data, top, error: "", loading: false });
              } catch (error) {
                toast.show(error instanceof Error ? error.message : String(error), "danger");
              } finally {
                setSaving(false);
              }
            }}
          >
            <Field label="Name">
              <Input name="name" required />
            </Field>
            <Field label="Description">
              <Textarea name="description" />
            </Field>
            <Field label="Price">
              <Input min={0} step="0.01" inputMode="decimal" name="price" required type="number" />
            </Field>
            <div className="flex justify-end gap-3">
              <Button variant="ghost" type="button" onClick={() => setModal(false)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? "Creating..." : "Create product"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
      <Dialog open={Boolean(editingProduct)} onOpenChange={(open) => !open && setEditingProduct(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Edit product</DialogTitle>
          </DialogHeader>
          {editingProduct ? (
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const formData = new FormData(event.currentTarget);
                setSaving(true);
                try {
                  const updatedProduct = {
                    ...editingProduct,
                    description: formData.get("description") || null,
                    name: formData.get("name"),
                    price: Number(formData.get("price")),
                  };

                  await api.updateProduct(editingProduct.id, {
                    description: updatedProduct.description,
                    name: updatedProduct.name,
                    price: updatedProduct.price,
                  });
                  setEditingProduct(null);
                  toast.show("Product updated.");
                  const data = await api.getProducts({ page, pageSize: 12 });
                  const top = currentRole === "Admin" ? await api.getHighestGrossingProducts({ limit: 8 }).catch(() => []) : [];
                  setState({
                    data: {
                      ...data,
                      items: (data.items || []).map((product) =>
                        product.id === updatedProduct.id ? { ...product, ...updatedProduct } : product
                      ),
                    },
                    top,
                    error: "",
                    loading: false,
                  });
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Name">
                <Input defaultValue={editingProduct.name} name="name" required />
              </Field>
              <Field label="Description">
                <Textarea defaultValue={editingProduct.description || ""} name="description" />
              </Field>
              <Field label="Price">
                <Input
                  defaultValue={editingProduct.price}
                  min={0}
                  step="0.01"
                  inputMode="decimal"
                  name="price"
                  required
                  type="number"
                />
              </Field>
              <div className="flex justify-end gap-3">
                <Button variant="ghost" type="button" onClick={() => setEditingProduct(null)}>
                  Cancel
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Saving..." : "Save changes"}
                </Button>
              </div>
            </form>
          ) : null}
        </DialogContent>
      </Dialog>
    </Page>
  );
}

function CompaniesPage({ api, currentRole, toast }) {
  const [page, setPage] = useState(1);
  const [state, setState] = useState({ data: null, top: [], error: "", loading: true });
  const [activeCompany, setActiveCompany] = useState(null);
  const [modal, setModal] = useState(false);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true, error: "" }));

    Promise.all([
      api.getCompanies({ page, pageSize: 12 }),
      currentRole === "Admin" ? api.getRevenueByCompany({}).catch(() => []) : Promise.resolve([]),
    ])
      .then(([data, top]) => {
        if (!active) {
          return;
        }

        setState({ data, top, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          top: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, page]);

  async function openCompany(company, contactsPage = 1, ordersPage = 1) {
    try {
      const [contacts, orders] = await Promise.all([
        currentRole === "SalesRep"
          ? Promise.resolve({ items: [] })
          : api.getContactsByCompany(company.id, { page: contactsPage, pageSize: 8 }).catch(() => ({ items: [], totalPages: 1, page: contactsPage })),
        currentRole === "Admin"
          ? api.getOrdersByCompany(company.id, { page: ordersPage, pageSize: 8 }).catch(() => ({ items: [], totalPages: 1, page: ordersPage }))
          : Promise.resolve({ items: [] }),
      ]);

      setActiveCompany({
        base: company,
        contacts,
        orders,
      });
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  return (
    <Page
      title={currentRole === "SalesRep" ? "Companies" : "Companies and contacts"}
      description={currentRole === "SalesRep" ? "Account coverage" : "Accounts, contacts, and orders"}
      action={
        currentRole === "Admin" ? (
          <Button onClick={() => setModal(true)}>
            <Plus className="h-4 w-4" />
            Create company
          </Button>
        ) : null
      }
    >
      {state.error ? (
        <EmptyState title="Companies unavailable" description={state.error} />
      ) : (
        <div className="grid gap-5 xl:grid-cols-[1.15fr_0.85fr]">
          <TableCard title="Company directory">
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <RowTable
                columns={currentRole === "SalesRep" ? ["Company", "Industry", "Created"] : ["Company", "Industry", "Created", "Actions"]}
                template={currentRole === "SalesRep" ? "1.2fr 0.8fr 0.8fr" : "1.2fr 0.8fr 0.8fr 0.7fr"}
                rows={(state.data?.items || []).map((company) => (
                  <div
                    key={company.id}
                    className="table-row"
                    style={{
                      gridTemplateColumns:
                        currentRole === "SalesRep"
                          ? "1.2fr 0.8fr 0.8fr"
                          : "1.2fr 0.8fr 0.8fr 0.7fr",
                    }}
                  >
                    <div className="font-medium text-white">{company.name}</div>
                    <div className="text-[var(--muted-foreground)]">{formatIndustry(company.industry)}</div>
                    <div className="text-[var(--muted-foreground)]">{formatDate(company.createdAt)}</div>
                    {currentRole === "SalesRep" ? null : (
                      <div>
                        <Button variant="ghost" size="sm" onClick={() => openCompany(company)}>
                          Detail
                        </Button>
                      </div>
                    )}
                  </div>
                ))}
              />
              <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
            </DataShell>
          </TableCard>
          {currentRole === "Admin" ? (
              <ChartCard
                title="Top company revenue"
                description=""
                items={(state.top || []).slice(0, 8)}
                labelKey="companyName"
                valueKey="revenue"
            />
          ) : null}
        </div>
      )}
      {activeCompany ? (
        <Card className="mt-5">
          <CardHeader>
            <div className="flex items-start justify-between">
              <div>
                <CardDescription>Company detail</CardDescription>
                <CardTitle>{activeCompany.base.name}</CardTitle>
                <CardDescription>{formatIndustry(activeCompany.base.industry)}</CardDescription>
              </div>
              <Button variant="ghost" onClick={() => setActiveCompany(null)}>
                Close detail
              </Button>
            </div>
          </CardHeader>
          <CardContent className="grid gap-5 lg:grid-cols-2">
            <TableCard title="Contacts">
              {currentRole === "SalesRep" ? (
                <p className="text-sm text-[var(--muted-foreground)]">
                  Contacts are not directly accessible for sales reps in this view.
                </p>
              ) : activeCompany.contacts.items?.length ? (
                <div className="space-y-3">
                  {activeCompany.contacts.items.map((contact) => (
                    <div
                      key={contact.id}
                      className="rounded-[22px] border border-white/8 bg-white/[0.03] p-4"
                    >
                      <p className="font-medium text-white">{contact.name}</p>
                      <p className="text-sm text-[var(--muted-foreground)]">
                        {contact.email}
                        {contact.phone ? ` · ${contact.phone}` : ""}
                      </p>
                    </div>
                  ))}
                  <Pager
                    page={activeCompany.contacts.page || 1}
                    setPage={(next) => openCompany(activeCompany.base, typeof next === "function" ? next(activeCompany.contacts.page || 1) : next, activeCompany.orders.page || 1)}
                    totalPages={activeCompany.contacts.totalPages || 1}
                  />
                </div>
              ) : (
                <p className="text-sm text-[var(--muted-foreground)]">No contacts returned.</p>
              )}
            </TableCard>
            {currentRole === "Admin" ? (
              <TableCard title="Company orders">
                {activeCompany.orders.items?.length ? (
                  <div className="space-y-3">
                    {activeCompany.orders.items.map((order) => (
                      <div
                        key={order.id}
                        className="rounded-[22px] border border-white/8 bg-white/[0.03] p-4"
                      >
                        <p className="font-medium text-white">Order #{order.id}</p>
                        <p className="text-sm text-[var(--muted-foreground)]">
                          {order.leadName} · {formatMoney(order.totalAmount)}
                        </p>
                      </div>
                    ))}
                    <Pager
                      page={activeCompany.orders.page || 1}
                      setPage={(next) => openCompany(activeCompany.base, activeCompany.contacts.page || 1, typeof next === "function" ? next(activeCompany.orders.page || 1) : next)}
                      totalPages={activeCompany.orders.totalPages || 1}
                    />
                  </div>
                ) : (
                  <p className="text-sm text-[var(--muted-foreground)]">No company orders returned.</p>
                )}
              </TableCard>
            ) : null}
          </CardContent>
        </Card>
      ) : null}
      <CreateCompanyDialog api={api} modal={modal} setModal={setModal} toast={toast} onRefresh={async () => {
        const data = await api.getCompanies({ page, pageSize: 12 });
        const top = currentRole === "Admin" ? await api.getRevenueByCompany({}).catch(() => []) : [];
        setState({ data, top, error: "", loading: false });
      }} />
    </Page>
  );
}

function CreateCompanyDialog({ api, modal, onRefresh, setModal, toast }) {
  const [saving, setSaving] = useState(false);

  return (
    <Dialog open={modal} onOpenChange={setModal}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Create company</DialogTitle>
          <DialogDescription>Admin-only account creation.</DialogDescription>
        </DialogHeader>
        <form
          className="space-y-4"
          onSubmit={async (event) => {
            event.preventDefault();
            const formData = new FormData(event.currentTarget);
            setSaving(true);
            try {
              await api.createCompany({
                industry: Number(formData.get("industry")),
                name: formData.get("name"),
              });
              setModal(false);
              toast.show("Company created.");
              await onRefresh();
            } catch (error) {
              toast.show(error instanceof Error ? error.message : String(error), "danger");
            } finally {
              setSaving(false);
            }
          }}
        >
          <Field label="Name">
            <Input name="name" required />
          </Field>
          <Field label="Industry">
            <SelectField name="industry" defaultValue={0}>
              {industries.map((industry) => (
                <option key={industry.value} value={industry.value}>
                  {industry.label}
                </option>
              ))}
            </SelectField>
          </Field>
          <div className="flex justify-end gap-3">
            <Button variant="ghost" type="button" onClick={() => setModal(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={saving}>
              {saving ? "Creating..." : "Create company"}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

function NoCallPage({ api }) {
  const [page, setPage] = useState(1);
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [state, setState] = useState({ data: null, error: "", loading: true });

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    api
      .getNoCallList({ page, pageSize: 12, search: deferredQuery.trim() || null })
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, deferredQuery, page]);

  return (
    <Page
      title="No-call compliance"
      description=""
      action={
        <label className="w-[200px]">
          <span className="mb-2 block text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
            Search
          </span>
          <Input
            placeholder="Search entries"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
          />
        </label>
      }
    >
      {state.error ? (
        <EmptyState title="No-call list unavailable" description={state.error} />
      ) : (
        <TableCard title="Blocked contacts and companies">
          <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <RowTable
              columns={["Entity", "Reason", "Created", "Expires", "Created by"]}
              template="1.4fr 1fr 0.8fr 0.8fr 1fr"
              rows={(state.data?.items || []).map((entry) => (
                <div
                  key={entry.id}
                  className="table-row"
                  style={{ gridTemplateColumns: "1.4fr 1fr 0.8fr 0.8fr 1fr" }}
                >
                  <div>
                    <p className="font-medium text-white">
                      {entry.contactName || entry.companyName || "Unknown"}
                    </p>
                    <p className="text-sm text-[var(--muted-foreground)]">{entry.contactEmail || "—"}</p>
                  </div>
                  <div className="text-[var(--muted-foreground)]">{entry.reason}</div>
                  <div className="text-[var(--muted-foreground)]">{formatDate(entry.createdAt)}</div>
                  <div className="text-[var(--muted-foreground)]">{formatDate(entry.expiresAt)}</div>
                  <div className="text-[var(--muted-foreground)]">
                    {entry.createdByEmail || `Employee #${entry.createdBy}`}
                  </div>
                </div>
              ))}
            />
            <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
          </DataShell>
        </TableCard>
      )}
    </Page>
  );
}

function ReportsPage({
  api,
  currentRole,
  currentUser,
  me,
  focusEmployee,
  setWorkspace,
  toast,
}) {
  const [page, setPage] = useState(1);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [reportEmployee, setReportEmployee] = useState(null);
  const [modal, setModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const reportAllowedRoles = useMemo(
    () => (currentRole === "Admin" ? ["SalesRep", "SalesManager"] : ["SalesRep"]),
    [currentRole]
  );

  useEffect(() => {
    if (!modal) {
      return;
    }

    if (currentRole === "SalesRep") {
      setReportEmployee({
        id: currentUser.employeeId,
        name: me?.name || `Employee #${currentUser.employeeId}`,
        role: "SalesRep",
      });
      return;
    }

    if (focusEmployee?.role === "SalesRep") {
      setReportEmployee(compactEmployee(focusEmployee));
      return;
    }

    setReportEmployee(null);
  }, [currentRole, currentUser.employeeId, focusEmployee, me?.name, modal]);

  async function loadReports(currentPage = page) {
    const data = await api.getActivityReports({ page: currentPage, pageSize: 12 });
    setState({ data, error: "", loading: false });
  }

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    api
      .getActivityReports({ page, pageSize: 12 })
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, page]);

  return (
    <Page
      title="Activity reports"
      description="Queue, monitor, and download reports"
      action={
        <div className="flex flex-col gap-3 md:flex-row md:items-end">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
          <Button onClick={() => setModal(true)}>
            <Plus className="h-4 w-4" />
            Request activity report
          </Button>
        </div>
      }
    >
      {state.error ? (
        <EmptyState title="Reports unavailable" description={state.error} />
      ) : (
        <TableCard title="Requested reports">
          <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <RowTable
              columns={["Employee", "Range", "Status", "Created", "Actions"]}
              template="1fr 1.2fr 0.8fr 0.8fr 1fr"
              rows={(state.data?.items || []).map((report) => (
                <div
                  key={report.reportId}
                  className="table-row"
                  style={{ gridTemplateColumns: "1fr 1.2fr 0.8fr 0.8fr 1fr" }}
                >
                  <div className="text-white">
                    {report.employeeName || `Employee #${report.employeeId}`}
                  </div>
                  <div className="text-[var(--muted-foreground)]">
                    {formatDate(report.startDate)} – {formatDate(report.endDate)}
                  </div>
                  <div>
                    <Badge variant={reportBadgeVariant(report.status)}>
                      {formatReportStatus(report.status)}
                    </Badge>
                  </div>
                  <div className="text-[var(--muted-foreground)]">{formatDate(report.createdAt)}</div>
                  <div className="flex gap-2">
                    <Button
                      size="sm"
                      variant="ghost"
                      onClick={async () => {
                        try {
                          const latest = await api.getActivityReport(report.reportId);
                          setState((current) => ({
                            ...current,
                            data: {
                              ...current.data,
                              items: current.data.items.map((item) =>
                                item.reportId === report.reportId ? { ...item, ...latest } : item
                              ),
                            },
                          }));
                        } catch (error) {
                          toast.show(error instanceof Error ? error.message : String(error), "danger");
                        }
                      }}
                    >
                      <RefreshCw className="h-4 w-4" />
                    </Button>
                    {formatReportStatus(report.status) === "Completed" ? (
                      <Button
                        size="sm"
                        variant="ghost"
                        onClick={async () => {
                          try {
                            const { blob, fileName } = await api.downloadActivityReport(report.reportId);
                            const url = URL.createObjectURL(blob);
                            const link = document.createElement("a");
                            link.href = url;
                            link.download = fileName;
                            document.body.appendChild(link);
                            link.click();
                            link.remove();
                            URL.revokeObjectURL(url);
                          } catch (error) {
                            toast.show(error instanceof Error ? error.message : String(error), "danger");
                          }
                        }}
                      >
                        <Download className="h-4 w-4" />
                      </Button>
                    ) : null}
                  </div>
                </div>
              ))}
            />
            <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} />
          </DataShell>
        </TableCard>
      )}
      <Dialog open={modal} onOpenChange={setModal}>
        <DialogContent>
            <DialogHeader>
              <DialogTitle>Request activity report</DialogTitle>
            </DialogHeader>
          <form
            className="space-y-4"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              setSaving(true);
              try {
                if (!reportEmployee?.id) {
                  throw new Error("Select an employee before queueing the report.");
                }

                await api.requestActivityReport(
                  Number(reportEmployee.id),
                  startOfDayIso(formData.get("startDate")),
                  endOfDayIso(formData.get("endDate"))
                );
                setModal(false);
                toast.show("Report queued.");
                await loadReports(1);
                setPage(1);
              } catch (error) {
                toast.show(error instanceof Error ? error.message : String(error), "danger");
              } finally {
                setSaving(false);
              }
            }}
          >
            <EmployeeSearchField
              api={api}
              allowedRoles={reportAllowedRoles}
              currentRole={currentRole}
              onSelect={setReportEmployee}
              selectedEmployee={reportEmployee}
            />
            <Field label="Start date">
              <Input defaultValue={todayInputValue()} name="startDate" required type="date" />
            </Field>
            <Field label="End date">
              <Input defaultValue={todayInputValue()} name="endDate" required type="date" />
            </Field>
            <div className="flex justify-end gap-3">
              <Button variant="ghost" type="button" onClick={() => setModal(false)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving || !reportEmployee?.id}>
                {saving ? "Queueing..." : "Queue report"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
    </Page>
  );
}

function ChartCard({ description, items, labelKey, title, valueKey }) {
  const max = Math.max(...items.map((item) => Number(item[valueKey] || 0)), 1);

  return (
    <Card className="min-w-0">
      <CardHeader>
        <CardTitle>{title}</CardTitle>
        {description ? <CardDescription>{description}</CardDescription> : null}
      </CardHeader>
      <CardContent className="min-w-0 space-y-4">
        {items.length ? (
          items.map((item) => {
            const value = Number(item[valueKey] || 0);
            const width = `${Math.max((value / max) * 100, 4)}%`;

            return (
              <div key={`${item[labelKey]}-${value}`} className="min-w-0 space-y-2">
                <div className="flex min-w-0 items-center justify-between gap-3">
                  <p className="min-w-0 truncate text-sm font-medium text-white">{item[labelKey]}</p>
                  <p className="shrink-0 text-sm text-[var(--muted-foreground)]">{formatMoney(value)}</p>
                </div>
                <div className="h-2 overflow-hidden rounded-full bg-white/6">
                  <div
                    className="h-full rounded-full bg-[linear-gradient(90deg,var(--accent),#3bb3ff)]"
                    style={{ width }}
                  />
                </div>
              </div>
            );
          })
        ) : (
          <p className="text-sm text-[var(--muted-foreground)]">No rows returned.</p>
        )}
      </CardContent>
    </Card>
  );
}

function PieChartCard({ items, labelKey, title, valueKey }) {
  const total = items.reduce((sum, item) => sum + Number(item[valueKey] || 0), 0);
  const colors = ["#1a69ff", "#3bb3ff", "#42b983", "#f0b45c", "#ee6d5e", "#7dd3fc"];
  let offset = 0;

  const slices = items.map((item, index) => {
    const value = Number(item[valueKey] || 0);
    const fraction = total > 0 ? value / total : 0;
    const dash = `${fraction * 100} ${100 - fraction * 100}`;
    const currentOffset = offset;
    offset -= fraction * 100;

    const rawLabel = item[labelKey];
    const label =
      labelKey === "industry" || String(labelKey).toLowerCase().includes("industry")
        ? formatIndustry(rawLabel)
        : rawLabel;

    return {
      color: colors[index % colors.length],
      dash,
      label,
      offset: currentOffset,
      value,
    };
  });

  return (
    <Card className="min-w-0">
      <CardHeader>
        <CardTitle>{title}</CardTitle>
      </CardHeader>
      <CardContent className="grid min-w-0 gap-6 lg:grid-cols-[220px_minmax(0,1fr)] lg:items-center">
        <div className="mx-auto">
          <svg viewBox="0 0 42 42" className="h-40 w-40 -rotate-90 sm:h-52 sm:w-52">
            <circle cx="21" cy="21" r="15.9155" fill="transparent" stroke="rgba(255,255,255,0.08)" strokeWidth="4" />
            {slices.map((slice) => (
              <circle
                key={slice.label}
                cx="21"
                cy="21"
                r="15.9155"
                fill="transparent"
                stroke={slice.color}
                strokeDasharray={slice.dash}
                strokeDashoffset={slice.offset}
                strokeWidth="4"
              />
            ))}
          </svg>
        </div>
        <div className="min-w-0 space-y-3">
          {slices.length ? (
            slices.map((slice) => (
              <div
                key={slice.label}
                className="flex min-w-0 items-center justify-between gap-3 rounded-[20px] border border-white/8 bg-white/[0.03] px-4 py-3"
              >
                <div className="flex min-w-0 items-center gap-3">
                  <span className="h-3 w-3 rounded-full" style={{ backgroundColor: slice.color }} />
                  <span className="truncate text-sm font-medium text-white">{slice.label}</span>
                </div>
                <div className="shrink-0 text-sm text-[var(--muted-foreground)]">{formatMoney(slice.value)}</div>
              </div>
            ))
          ) : (
            <p className="text-sm text-[var(--muted-foreground)]">No rows returned.</p>
          )}
        </div>
      </CardContent>
    </Card>
  );
}

function Metric({ label, value }) {
  return (
    <div className="rounded-[22px] border border-white/8 bg-white/[0.03] p-4">
      <p className="text-xs uppercase tracking-[0.18em] text-[var(--muted-foreground)]">{label}</p>
      <p className="mt-2 text-2xl font-semibold text-white">{value}</p>
    </div>
  );
}

function Field({ children, className, label }) {
  return (
    <div className={cn("space-y-2", className)}>
      <Label>{label}</Label>
      {children}
    </div>
  );
}

function toDatetimeLocal(value) {
  if (!value) {
    return "";
  }

  const date = new Date(value);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");

  return `${year}-${month}-${day}T${hours}:${minutes}`;
}

export default App;
