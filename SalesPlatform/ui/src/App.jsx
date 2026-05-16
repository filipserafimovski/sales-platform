import {
  ArchiveRestore,
  BarChart3,
  BriefcaseBusiness,
  Building2,
  ChevronDown,
  ClipboardList,
  Download,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  PhoneOff,
  RefreshCw,
  ShoppingCart,
  Sun,
  Users,
} from "lucide-react";
import {
  useEffect,
  useMemo,
  useState,
  startTransition,
} from "react";
import {
  Navigate,
  NavLink,
  Route,
  Routes,
  useLocation,
  useNavigate,
} from "react-router-dom";
import {
  Avatar,
  AvatarFallback,
} from "@/components/ui/avatar";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
} from "@/components/ui/card";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { ScrollArea } from "@/components/ui/scroll-area";
import { Separator } from "@/components/ui/separator";
import {
  Sheet,
  SheetClose,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { Toaster } from "@/components/ui/sonner";
import {
  Tabs,
  TabsList,
  TabsTrigger,
} from "@/components/ui/tabs";
import { toast as sonnerToast } from "sonner";
import { PublicAccessPage } from "@/components/PublicAccessPage";
import { createApi } from "@/lib/api";
import {
  sessionKey,
  workspaceKey,
} from "@/lib/app-constants";
import {
  canUseFocusEmployee,
  clearWorkspaceFocus,
  loadStoredJson,
  normalizeEmployee,
  saveStoredJson,
} from "@/lib/app-helpers";
import { DashboardPage } from "@/pages/DashboardPage";
import { TeamPage } from "@/pages/TeamPage";
import { LeadsPage } from "@/pages/LeadsPage";
import { FollowUpsPage } from "@/pages/FollowUpsPage";
import { OrdersPage } from "@/pages/OrdersPage";
import { ProductsPage } from "@/pages/ProductsPage";
import { CompaniesPage } from "@/pages/CompaniesPage";
import { NoCallPage } from "@/pages/NoCallPage";
import { ReportsPage } from "@/pages/ReportsPage";
import { AutomationPage } from "@/pages/AutomationPage";
import { ArchivePage } from "@/pages/ArchivePage";
import {
  formatRole,
  initials,
  normalizeRole,
} from "@/lib/utils";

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
  { icon: RefreshCw, label: "Automation", path: "/automation" },
  { icon: ArchiveRestore, label: "Archive", path: "/archive", roles: ["Admin"] },
];

const themePreferenceKey = "sales-platform-ui-v2-theme";

function loadThemePreference() {
  try {
    return localStorage.getItem(themePreferenceKey) === "light" ? "light" : "dark";
  } catch {
    return "dark";
  }
}

function saveThemePreference(theme) {
  try {
    localStorage.setItem(themePreferenceKey, theme);
  } catch {
    // Ignore storage failures and keep the current in-memory preference.
  }
}

function getActiveNavPath(pathname) {
  if (pathname === "/" || pathname === "/dashboard") {
    return "/dashboard";
  }

  return navItems
    .map((item) => item.path)
    .sort((first, second) => second.length - first.length)
    .find((path) => pathname.startsWith(path)) || "/dashboard";
}

function ThemeToggle({ className, onToggle, theme }) {
  const isDark = theme === "dark";
  const Icon = isDark ? Sun : Moon;

  return (
    <Button
      type="button"
      variant="outline"
      size="icon-sm"
      className={className}
      onClick={onToggle}
      aria-label={isDark ? "Switch to light mode" : "Switch to dark mode"}
      title={isDark ? "Switch to light mode" : "Switch to dark mode"}
    >
      <Icon className="h-4 w-4" />
    </Button>
  );
}

function useToast() {
  return useMemo(
    () => ({
      show(message, tone = "neutral", options = {}) {
        const notify = tone === "danger" ? sonnerToast.error : sonnerToast.success;
        return notify(message, { duration: 2600, ...options });
      },
    }),
    []
  );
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
  const [theme, setTheme] = useState(() => loadThemePreference());
  const [workspace, setWorkspace] = useState(() =>
    loadStoredJson(workspaceKey, { dashboardRange: 30, focusEmployee: null, focusEmployeeId: null })
  );
  const toast = useToast();
  const bootstrap = useBootstrap(session, setSession);

  useEffect(() => {
    document.documentElement.classList.remove("dark", "light");
    document.documentElement.classList.add(theme);
    saveThemePreference(theme);
  }, [theme]);

  function toggleTheme() {
    setTheme((current) => (current === "dark" ? "light" : "dark"));
  }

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
    <div className={`${theme} min-h-screen bg-[var(--background-soft)] text-[var(--text)]`}>
      <div className="grain" />
      {!session?.token ? (
        <PublicAccessPage
          context={context}
          themeToggle={
            <ThemeToggle
              theme={theme}
              onToggle={toggleTheme}
              className="rounded-xl border-white/10 bg-[var(--panel-soft)] text-slate-300 shadow-lg hover:bg-[var(--panel-soft-strong)] hover:text-white"
            />
          }
        />
      ) : (
        <AuthenticatedApp context={context} theme={theme} toggleTheme={toggleTheme} />
      )}
      <Toaster richColors position="bottom-right" />
    </div>
  );
}

function AuthenticatedApp({ context, theme, toggleTheme }) {
  const navigate = useNavigate();
  const location = useLocation();
  const currentRole = normalizeRole(context.session.user.role);
  const currentName =
    context.me?.name ||
    context.session.displayName ||
    `Employee #${context.session.user.employeeId}`;
  const activeNavPath = getActiveNavPath(location.pathname);
  const visibleNavItems = navItems.filter((item) => !item.roles || item.roles.includes(currentRole));

  const workspaceFocusEmployee =
    context.workspace.focusEmployee &&
    Number(context.workspace.focusEmployee.id) === Number(context.workspace.focusEmployeeId)
      ? normalizeEmployee(context.workspace.focusEmployee)
      : null;
  const focusedEmployee = canUseFocusEmployee(workspaceFocusEmployee, currentRole)
    ? workspaceFocusEmployee
    : null;
  const workspaceFocusEmployeeId = context.workspace.focusEmployeeId
    ? Number(context.workspace.focusEmployeeId)
    : null;

  useEffect(() => {
    if (!context.ready) {
      return undefined;
    }

    if (!workspaceFocusEmployeeId) {
      if (context.workspace.focusEmployee) {
        context.setWorkspace((current) => clearWorkspaceFocus(current));
      }

      return undefined;
    }

    if (!canUseFocusEmployee(workspaceFocusEmployee, currentRole)) {
      context.setWorkspace((current) =>
        Number(current.focusEmployeeId) === workspaceFocusEmployeeId
          ? clearWorkspaceFocus(current)
          : current
      );
      return undefined;
    }

    if (currentRole === "SalesManager") {
      const ownsFocus =
        !workspaceFocusEmployee?.managerId ||
        Number(workspaceFocusEmployee.managerId) === Number(context.session.user.employeeId);

      if (!ownsFocus) {
        context.setWorkspace((current) =>
          Number(current.focusEmployeeId) === workspaceFocusEmployeeId
            ? clearWorkspaceFocus(current)
            : current
        );
      }

      return undefined;
    }
  }, [
    context.ready,
    context.setWorkspace,
    context.session.user.employeeId,
    context.workspace.focusEmployee?.id,
    context.workspace.focusEmployee?.managerId,
    context.workspace.focusEmployee?.role,
    currentRole,
    workspaceFocusEmployeeId,
  ]);

  if (!context.ready) {
    return (
      <div className="app-shell">
        <Skeleton className="h-[min(70vh,520px)] rounded-2xl" />
      </div>
    );
  }

  function onLogout() {
    context.setSession(null);
    context.setWorkspace({ dashboardRange: 30, focusEmployee: null, focusEmployeeId: null });
    startTransition(() => navigate("/dashboard"));
  }

  return (
    <div className="app-shell">
      <div className="grid min-h-[calc(100vh-32px)] gap-4 min-[1180px]:grid-cols-[252px_minmax(0,1fr)]">
        <aside className="hidden self-start min-[1180px]:sticky min-[1180px]:top-5 min-[1180px]:block">
          <Card className="overflow-hidden border-white/10 bg-[var(--panel)] shadow-2xl ring-1 ring-white/5 backdrop-blur-xl">
            <CardContent className="space-y-6 p-4">
              <div className="flex items-center gap-3">
                <Avatar size="lg" className="rounded-xl after:border-white/10">
                  <AvatarFallback className="app-brand-avatar rounded-xl bg-white text-sm font-semibold text-slate-950">
                    SP
                  </AvatarFallback>
                </Avatar>
                <div>
                  <p className="text-[11px] uppercase tracking-[0.24em] text-slate-500">
                    Sales Platform
                  </p>
                  <p className="text-base font-semibold text-white">
                    Revenue Workspace
                  </p>
                </div>
                <ThemeToggle
                  theme={theme}
                  onToggle={toggleTheme}
                  className="ml-auto rounded-xl border-white/10 bg-[var(--panel-soft)] text-slate-300 hover:bg-[var(--panel-soft-strong)] hover:text-white"
                />
              </div>
              <Tabs orientation="vertical" value={activeNavPath} className="gap-0">
                <TabsList
                  variant="line"
                  className="flex h-auto w-full flex-col items-stretch justify-start gap-1.5 bg-transparent p-0 text-slate-400"
                >
                  {visibleNavItems.map((item) => {
                    const Icon = item.icon;
                    return (
                      <TabsTrigger
                        key={item.path}
                        value={item.path}
                        asChild
                        className="h-auto w-full justify-start rounded-xl px-3 py-2.5 text-sm text-slate-400 hover:bg-[var(--panel-soft)] hover:text-white data-active:bg-[rgba(18,86,215,0.24)] data-active:text-white data-active:ring-1 data-active:ring-[rgba(18,86,215,0.28)] data-active:shadow-lg"
                      >
                        <NavLink to={item.path}>
                          <Icon className="h-4 w-4" />
                          <span>{item.label}</span>
                        </NavLink>
                      </TabsTrigger>
                    );
                  })}
                </TabsList>
              </Tabs>
              <Separator className="bg-white/8" />
              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button
                    variant="outline"
                    className="h-auto w-full justify-start gap-2 rounded-xl border-white/10 bg-[var(--panel-soft)] px-3 py-2 text-left text-xs text-white hover:bg-[var(--panel-soft-strong)]"
                  >
                    <Avatar size="sm" className="after:border-white/10">
                      <AvatarFallback className="bg-[rgba(18,86,215,0.2)] text-[10px] font-semibold text-white">
                        {initials(currentName)}
                      </AvatarFallback>
                    </Avatar>
                    <span className="min-w-0 flex-1">
                      <span className="block text-[10px] uppercase tracking-[0.14em] text-slate-500">Account</span>
                      <span className="block truncate text-xs font-medium text-white">{currentName}</span>
                    </span>
                    <ChevronDown className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="start" className="min-w-56 border-white/10 bg-[var(--panel)] text-white">
                  <div className="px-2 py-1.5 text-[11px] text-slate-400">{formatRole(currentRole)}</div>
                  <DropdownMenuItem className="cursor-pointer text-slate-200 focus:bg-[rgba(18,86,215,0.18)] focus:text-white" onClick={onLogout}>
                    <LogOut className="h-4 w-4" />
                    Log out
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            </CardContent>
          </Card>
        </aside>
        <main className="min-w-0">
          <div className="mb-3 rounded-2xl border border-white/10 bg-[var(--panel)] px-2 py-2 shadow-xl backdrop-blur-xl min-[1180px]:hidden">
            <div className="flex min-w-0 items-center justify-between gap-2">
              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button
                    variant="outline"
                    className="flex h-8 min-w-0 max-w-[260px] flex-1 items-center justify-start gap-1.5 rounded-lg border-white/10 bg-[var(--panel-soft)] px-2 text-[10px] text-white hover:bg-[var(--panel-soft-strong)]"
                  >
                    <Avatar size="sm" className="size-5 after:border-white/10">
                      <AvatarFallback className="bg-[rgba(18,86,215,0.2)] text-[9px] font-semibold text-white">
                        {initials(currentName)}
                      </AvatarFallback>
                    </Avatar>
                    <span className="min-w-0 truncate">{currentName}</span>
                    <ChevronDown className="h-3 w-3 shrink-0 text-slate-400" />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="start" className="min-w-52 border-white/10 bg-[var(--panel)] text-white">
                  <div className="px-2 py-1.5 text-[11px] text-slate-400">{formatRole(currentRole)}</div>
                  <DropdownMenuItem className="cursor-pointer text-slate-200 focus:bg-[rgba(18,86,215,0.18)] focus:text-white" onClick={onLogout}>
                    <LogOut className="h-4 w-4" />
                    Log out
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
              <ThemeToggle
                theme={theme}
                onToggle={toggleTheme}
                className="h-8 w-8 shrink-0 rounded-lg border-white/10 bg-[var(--panel-soft)] text-slate-300 hover:bg-[var(--panel-soft-strong)] hover:text-white min-[1180px]:hidden"
              />
              <Sheet>
                <SheetTrigger asChild>
                  <Button
                    type="button"
                    variant="outline"
                    size="icon-sm"
                    className="h-8 w-8 shrink-0 rounded-lg border-white/10 bg-[var(--panel-soft)] text-white hover:bg-[var(--panel-soft-strong)]"
                    aria-label="Open navigation"
                  >
                    <Menu className="h-4 w-4" />
                  </Button>
                </SheetTrigger>
                <SheetContent
                  side="right"
                  className="w-[min(86vw,320px)] border-white/10 bg-[var(--panel)] text-white"
                >
                  <SheetHeader className="border-b border-white/10 px-4 py-3">
                    <SheetTitle className="text-white">Navigation</SheetTitle>
                    <SheetDescription className="text-slate-400">
                      {currentName} · {formatRole(currentRole)}
                    </SheetDescription>
                  </SheetHeader>
                  <ScrollArea className="min-h-0 flex-1 px-3">
                    <Tabs orientation="vertical" value={activeNavPath} className="gap-0">
                      <TabsList variant="line" className="flex h-auto w-full flex-col items-stretch gap-1 bg-transparent p-0">
                        {visibleNavItems.map((item) => {
                          const Icon = item.icon;
                          return (
                            <TabsTrigger
                              key={item.path}
                              value={item.path}
                              asChild
                              className="h-auto w-full justify-start rounded-xl px-3 py-2 text-sm text-slate-300 hover:bg-[var(--panel-soft)] hover:text-white data-active:bg-[rgba(18,86,215,0.24)] data-active:text-white data-active:ring-1 data-active:ring-[rgba(18,86,215,0.28)]"
                            >
                              <SheetClose asChild>
                                <NavLink to={item.path}>
                                  <Icon className="h-4 w-4" />
                                  <span>{item.label}</span>
                                </NavLink>
                              </SheetClose>
                            </TabsTrigger>
                          );
                        })}
                      </TabsList>
                    </Tabs>
                  </ScrollArea>
                </SheetContent>
              </Sheet>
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
                  workspace={context.workspace}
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
                  workspace={context.workspace}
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
                  workspace={context.workspace}
                />
              }
            />
            <Route
              path="/orders"
              element={
                <OrdersPage
                  api={context.api}
                  currentRole={currentRole}
                  currentUser={context.session.user}
                  me={context.me}
                  focusEmployee={focusedEmployee}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                  workspace={context.workspace}
                />
              }
            />
            <Route
              path="/products"
              element={<ProductsPage api={context.api} currentRole={currentRole} toast={context.toast} />}
            />
            <Route
              path="/companies"
              element={
                <CompaniesPage
                  api={context.api}
                  currentRole={currentRole}
                  setWorkspace={context.setWorkspace}
                  toast={context.toast}
                />
              }
            />
            <Route
              path="/nocall"
              element={<NoCallPage api={context.api} currentRole={currentRole} toast={context.toast} />}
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
            <Route
              path="/automation"
              element={<AutomationPage api={context.api} />}
            />
            <Route
              path="/archive"
              element={<ArchivePage api={context.api} currentRole={currentRole} toast={context.toast} />}
            />
            <Route path="*" element={<Navigate to="/dashboard" replace />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}

export default App;
