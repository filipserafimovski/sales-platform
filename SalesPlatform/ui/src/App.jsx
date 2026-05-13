import {
  ArchiveRestore,
  ArrowRight,
  ArrowUpDown,
  BarChart3,
  BriefcaseBusiness,
  Building2,
  CalendarDays,
  CheckCircle2,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  Clock3,
  ClipboardList,
  Download,
  Info,
  LayoutDashboard,
  Lock,
  LogOut,
  Menu,
  MoreHorizontal,
  PhoneOff,
  Plus,
  RefreshCw,
  Search,
  ShoppingCart,
  ShieldAlert,
  Trash2,
  Unlock,
  UserX,
  Users,
  XCircle,
  Pencil,
  Target
} from "lucide-react";
import {
  Children,
  isValidElement,
  useDeferredValue,
  useEffect,
  useMemo,
  useRef,
  useState,
  startTransition,
} from "react";
import { Navigate, NavLink, Route, Routes, useLocation, useNavigate } from "react-router-dom";
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  XAxis,
  YAxis,
} from "recharts";
import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@/components/ui/alert";
import { Avatar, AvatarFallback } from "@/components/ui/avatar";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import {
  ChartContainer,
  ChartTooltip,
  ChartTooltipContent,
} from "@/components/ui/chart";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Field as UiField, FieldContent, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import { Label } from "@/components/ui/label";
import {
  Pagination,
  PaginationContent,
  PaginationItem,
} from "@/components/ui/pagination";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Progress } from "@/components/ui/progress";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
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
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import { toast as sonnerToast } from "sonner";
import { PublicAccessPage } from "@/components/PublicAccessPage";
import { createApi } from "@/lib/api";
import {
  cn,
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
} from "@/lib/utils";

const sessionKey = "sales-platform-ui-v2-session";
const workspaceKey = "sales-platform-ui-v2-workspace";
const operationalPageSize = 10;
const pageSizeOptions = [10, 25, 50, 100];
const softDeletedLeadTargetError =
  "Contact or company already exists but is marked for deletion";
const softDeletedCompanyError = "Company already exists but is marked for deletion";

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

const defaultSort = { sortBy: null, sortDirection: "desc" };

function getSortParams(sort) {
  return sort?.sortBy
    ? { sortBy: sort.sortBy, sortDirection: sort.sortDirection || "desc" }
    : {};
}

function nextSort(currentSort, sortBy, defaultDirection = "asc") {
  if (currentSort?.sortBy !== sortBy) {
    return { sortBy, sortDirection: defaultDirection };
  }

  return {
    sortBy,
    sortDirection: currentSort.sortDirection === "asc" ? "desc" : "asc",
  };
}

function sortableColumn(label, sortBy, sort, setSort, setPage, defaultDirection = "asc") {
  return {
    label,
    sortBy,
    sortDirection: sort?.sortBy === sortBy ? sort.sortDirection : null,
    onSort: () => {
      setSort((current) => nextSort(current, sortBy, defaultDirection));
      setPage?.(1);
    },
  };
}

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
  { icon: RefreshCw, label: "Automation", path: "/automation" },
  { icon: ArchiveRestore, label: "Archive", path: "/archive", roles: ["Admin"] },
];

function getActiveNavPath(pathname) {
  if (pathname === "/" || pathname === "/dashboard") {
    return "/dashboard";
  }

  return navItems
    .map((item) => item.path)
    .sort((first, second) => second.length - first.length)
    .find((path) => pathname.startsWith(path)) || "/dashboard";
}

function DataShell({ children, loading, skeleton }) {
  if (loading) {
    return skeleton;
  }

  return children;
}

function SectionHeading({ title, description, action }) {
  return (
    <div className="flex flex-col gap-2 sm:gap-3 xl:flex-row xl:items-start xl:justify-between">
      <div className="min-w-0 space-y-2">
        <div className="space-y-1">
          <h1 className="text-base font-semibold tracking-tight text-white sm:text-lg md:text-xl">
            {title}
          </h1>
          {description ? (
            <p className="max-w-3xl text-[10px] text-slate-400 sm:text-sm">{description}</p>
          ) : null}
        </div>
      </div>
      {action ? <div className="min-w-0 xl:shrink-0">{action}</div> : null}
    </div>
  );
}

function extractOptionLabel(node) {
  if (typeof node === "string" || typeof node === "number") {
    return String(node);
  }

  if (Array.isArray(node)) {
    return node.map(extractOptionLabel).join("");
  }

  if (isValidElement(node)) {
    return extractOptionLabel(node.props.children);
  }

  return "";
}

function SelectField({
  children,
  className,
  defaultValue,
  name,
  onChange,
  onValueChange,
  placeholder = "Select an option",
  value,
  ...props
}) {
  const options = useMemo(
    () =>
      Children.toArray(children)
        .filter(isValidElement)
        .map((child) => ({
          label: extractOptionLabel(child.props.children),
          value: String(child.props.value ?? ""),
        })),
    [children]
  );
  const controlled = value !== undefined && value !== null;
  const [internalValue, setInternalValue] = useState(
    String(controlled ? value : defaultValue ?? options[0]?.value ?? "")
  );

  useEffect(() => {
    if (!controlled) {
      setInternalValue(String(defaultValue ?? options[0]?.value ?? ""));
    }
  }, [controlled, defaultValue, options]);

  const currentValue = controlled ? String(value ?? "") : internalValue;

  function handleValueChange(nextValue) {
    if (!controlled) {
      setInternalValue(nextValue);
    }

    onValueChange?.(nextValue);
    onChange?.({ target: { value: nextValue } });
  }

  return (
    <>
      {name ? <input type="hidden" name={name} value={currentValue} /> : null}
      <Select value={currentValue} onValueChange={handleValueChange} {...props}>
        <SelectTrigger className={cn("w-full justify-between bg-[var(--field)] text-white", className)}>
          <SelectValue placeholder={placeholder} />
        </SelectTrigger>
        <SelectContent className="border-white/10 bg-[var(--panel)] text-white">
          {options.map((option) => (
            <SelectItem key={`${name || "select"}-${option.value}`} value={option.value}>
              {option.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </>
  );
}

function parseInputDate(value) {
  if (!value) {
    return undefined;
  }

  const [datePart] = String(value).split("T");
  const [year, month, day] = datePart.split("-").map(Number);

  if (!year || !month || !day) {
    return undefined;
  }

  return new Date(year, month - 1, day);
}

function formatInputDate(date) {
  if (!date) {
    return "";
  }

  const value = date instanceof Date ? date : new Date(date);
  const year = value.getFullYear();
  const month = String(value.getMonth() + 1).padStart(2, "0");
  const day = String(value.getDate()).padStart(2, "0");

  return `${year}-${month}-${day}`;
}

function splitDateTimeValue(value) {
  const fallbackDate = todayInputValue();
  const fallbackTime = "10:00";
  const [rawDate, rawTime] = String(value || "").split("T");
  const date = rawDate || fallbackDate;
  const time = (rawTime || fallbackTime).slice(0, 5);

  return { date, time };
}

function DatePickerField({
  allowEmpty = false,
  defaultValue,
  mode = "date",
  name,
  placeholder = "Select date",
  required = false,
}) {
  const initial =
    allowEmpty && !defaultValue
      ? { date: "", time: "10:00" }
      : splitDateTimeValue(defaultValue || (mode === "datetime" ? `${todayInputValue()}T10:00` : todayInputValue()));
  const [date, setDate] = useState(initial.date);
  const [time, setTime] = useState(initial.time);
  const [open, setOpen] = useState(false);
  const value = date ? (mode === "datetime" ? `${date}T${time}` : date) : "";

  return (
    <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_140px]">
      <input type="hidden" name={name} value={value} data-required={required ? "true" : undefined} />
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="outline"
            className="h-9 w-full justify-start gap-2 border-white/10 bg-[var(--field)] text-left text-sm font-normal text-white hover:bg-[var(--panel-soft-strong)]"
          >
            <CalendarDays className="h-4 w-4 text-[var(--accent-soft)]" />
            <span className="min-w-0 truncate">
              {date ? formatDate(parseInputDate(date)) : placeholder}
            </span>
          </Button>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-auto border-white/10 bg-[rgba(5,17,32,0.98)] p-2 text-white">
          <Calendar
            mode="single"
            selected={parseInputDate(date)}
            onSelect={(nextDate) => {
              if (nextDate) {
                setDate(formatInputDate(nextDate));
                setOpen(false);
              }
            }}
            className="text-white"
          />
        </PopoverContent>
      </Popover>
      {mode === "datetime" ? (
        <Input
          aria-label={`${name} time`}
          className="h-9 min-w-[8.75rem] bg-[var(--field)] pr-1 text-sm text-white"
          type="time"
          value={time}
          onChange={(event) => setTime(event.target.value || "00:00")}
        />
      ) : null}
    </div>
  );
}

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

function canUseFocusEmployee(employee, currentRole) {
  const role = normalizeRole(employee?.role);

  if (currentRole === "Admin") {
    return role === "SalesManager" || role === "SalesRep";
  }

  if (currentRole === "SalesManager") {
    return role === "SalesRep";
  }

  return false;
}

function clearWorkspaceFocus(current, refreshDashboard = false) {
  return {
    ...current,
    focusEmployee: null,
    focusEmployeeId: null,
    ...(refreshDashboard
      ? { dataRefreshTick: Number(current.dataRefreshTick || 0) + 1 }
      : {}),
  };
}

function getLeaderboardRankStyle(rank) {
  return (
    {
      1: {
        badge: "border-amber-300/40 bg-amber-400/15 text-amber-100 shadow-[0_0_30px_rgba(251,191,36,0.15)]",
        row: "border-amber-300/25 bg-[rgba(251,191,36,0.06)]",
      },
      2: {
        badge: "border-cyan-100/55 bg-cyan-100/18 text-cyan-50 shadow-[0_0_34px_rgba(224,242,254,0.18)]",
        row: "border-cyan-100/30 bg-[rgba(224,242,254,0.06)]",
      },
      3: {
        badge: "border-orange-300/35 bg-orange-500/12 text-orange-100 shadow-[0_0_30px_rgba(249,115,22,0.12)]",
        row: "border-orange-300/20 bg-[rgba(249,115,22,0.06)]",
      },
    }[Number(rank)] || {
      badge: "border-white/8 bg-white/6 text-white",
      row: "border-white/8 bg-[var(--panel-soft)]",
    }
  );
}

function shouldShowDescriptionDisclosure(description) {
  return String(description || "").trim().length > 72;
}

function formatIndustry(value) {
  return industries.find((item) => item.value === Number(value))?.label || String(value || "Unknown");
}

function formatCompanyIndustry(company) {
  return company?.customIndustryName || formatIndustry(company?.industry);
}

function formatLeadContactLine(lead) {
  const phone = lead?.phone || lead?.contactPhone || lead?.contactPhoneNumber;
  return phone ? `${lead.contactEmail} · ${phone}` : lead.contactEmail;
}

function formatPursuitPeriod(item) {
  return `${formatDate(item.createdAt)} - ${
    item.lastCompletedFollowUpAt ? formatDate(item.lastCompletedFollowUpAt) : ""
  }`;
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
    <div className="dark min-h-screen bg-[#08111d] text-white">
      <div className="grain" />
      {!session?.token ? (
        <PublicAccessPage context={context} />
      ) : (
        <AuthenticatedApp context={context} />
      )}
      <Toaster richColors position="bottom-right" />
    </div>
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
                  <AvatarFallback className="rounded-xl bg-white text-sm font-semibold text-slate-950">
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

function Page({ action, children, className = "", description, title }) {
  return (
    <div className={cn("space-y-2.5 sm:space-y-4 md:space-y-5", className)}>
      <SectionHeading
        action={action}
        description={description}
        title={title}
      />
      {children}
    </div>
  );
}

function parseFormattedNumber(value) {
  if (typeof value === "number") {
    return { numericValue: value, prefix: "", suffix: "" };
  }

  const text = String(value ?? "");
  const match = text.match(/^([^0-9.-]*)(-?[0-9,.]+(?:\.[0-9]+)?)(.*)$/);

  if (!match) {
    return { numericValue: Number.NaN, prefix: "", suffix: "" };
  }

  return {
    numericValue: Number(match[2].replaceAll(",", "")),
    prefix: match[1] || "",
    suffix: match[3] || "",
  };
}

function AnimatedStatValue({ value }) {
  const { numericValue, prefix, suffix } = parseFormattedNumber(value);
  const canAnimate = Number.isFinite(numericValue);
  const decimals =
    typeof value === "string" && value.includes(".") ? value.match(/\.([0-9]+)/)?.[1]?.length || 0 : 0;
  const currency = typeof value === "string" && value.trim().startsWith("$");
  const [displayValue, setDisplayValue] = useState(canAnimate ? 0 : value);

  useEffect(() => {
    if (!canAnimate) {
      setDisplayValue(value);
      return undefined;
    }

    let frameId = 0;
    const start = performance.now();
    const duration = 650;

    function tick(now) {
      const progress = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - progress, 3);
      const nextValue = numericValue * eased;
      setDisplayValue(decimals ? nextValue.toFixed(decimals) : Math.round(nextValue));

      if (progress < 1) {
        frameId = requestAnimationFrame(tick);
      }
    }

    frameId = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frameId);
  }, [canAnimate, decimals, numericValue, value]);

  const formattedDisplay =
    canAnimate && currency
      ? Number(displayValue).toLocaleString("en-US", {
          maximumFractionDigits: decimals,
          minimumFractionDigits: decimals,
        })
      : displayValue;

  return <>{canAnimate ? `${prefix}${formattedDisplay}${suffix}` : value}</>;
}

function StatsGrid({ contentClassName = "", items }) {
  const columnClassName =
    items.length >= 5
      ? "sm:grid-cols-5"
      : items.length === 4
        ? "sm:grid-cols-4"
        : items.length === 3
          ? "sm:grid-cols-3"
          : "sm:grid-cols-2";

  return (
    <Card className="mx-auto w-full max-w-none overflow-hidden rounded-none border-x-0 border-y border-white/10 bg-[linear-gradient(90deg,transparent,rgba(8,22,40,0.72)_3%,rgba(8,22,40,0.96)_16%,rgba(8,22,40,0.98)_50%,rgba(8,22,40,0.96)_84%,rgba(8,22,40,0.72)_97%,transparent)] shadow-none ring-0 backdrop-blur-xl">
      <CardContent className="p-0">
        <div className="h-px bg-gradient-to-r from-[rgba(26,105,255,0.85)] via-[rgba(59,179,255,0.45)] to-transparent" />
        <div className={cn("mx-auto max-w-[1180px] divide-y divide-white/8 sm:grid sm:divide-x sm:divide-y-0", columnClassName, contentClassName)}>
          {items.map((item) => (
            <div key={item.label} className="min-w-0 p-2.5 sm:p-3">
              <div className="flex items-center justify-between gap-2">
                <div className="flex min-w-0 items-center gap-1.5">
                  {item.icon ? (
                    <span className="flex size-6 shrink-0 items-center justify-center rounded-md border border-blue-400/20 bg-blue-500/12 text-blue-200">
                      <item.icon className="h-3.5 w-3.5" />
                    </span>
                  ) : null}
                  <span className="truncate text-[9px] uppercase tracking-[0.12em] text-slate-500 sm:text-[10px]">
                    {item.label}
                  </span>
                </div>
                {item.tooltip ? <InfoTooltip content={item.tooltip} /> : null}
              </div>
              <div className="mt-2 flex items-end justify-between gap-2 sm:block">
                <p className="truncate text-xl font-semibold leading-none text-white sm:text-2xl">
                  <AnimatedStatValue value={item.value} />
                </p>
                <p className="truncate text-[10px] text-slate-400 sm:mt-1.5 sm:text-xs">{item.meta}</p>
              </div>
            </div>
          ))}
        </div>
      </CardContent>
    </Card>
  );
}

function InfoTooltip({ content }) {
  return (
    <>
      <Popover>
        <PopoverTrigger asChild>
          <button
            type="button"
            className="inline-flex size-4 shrink-0 items-center justify-center rounded-full text-slate-500 hover:text-white sm:hidden"
            aria-label="More information"
            onClick={(event) => event.stopPropagation()}
          >
            <Info className="h-3.5 w-3.5" />
          </button>
        </PopoverTrigger>
        <PopoverContent
          align="center"
          side="top"
          className="w-[min(16rem,calc(100vw-2rem))] border-white/10 bg-[var(--panel)] text-xs leading-relaxed text-white shadow-xl"
        >
          {content}
        </PopoverContent>
      </Popover>
      <Tooltip>
        <TooltipTrigger asChild>
          <button
            type="button"
            className="hidden size-4 shrink-0 items-center justify-center rounded-full text-slate-500 hover:text-white sm:inline-flex"
            aria-label="More information"
          >
            <Info className="h-3.5 w-3.5" />
          </button>
        </TooltipTrigger>
        <TooltipContent className="max-w-64 border-white/10 bg-[var(--panel)] text-xs text-white">
          {content}
        </TooltipContent>
      </Tooltip>
    </>
  );
}

function ConfirmationDialog({
  confirmDisabled = false,
  confirmLabel = "Confirm",
  description,
  onConfirm,
  onOpenChange,
  open,
  title,
}) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="w-[min(92vw,440px)]">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>
        <DialogFooter>
          <Button type="button" variant="ghost" onClick={() => onOpenChange(false)}>
            Cancel
          </Button>
          <Button type="button" variant="destructive" onClick={onConfirm} disabled={confirmDisabled}>
            {confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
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
      .getEmployees({ page, pageSize: 6, search: deferredSearch })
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
    <div className="w-full max-w-[280px] sm:max-w-[300px] md:max-w-[320px] xl:max-w-[300px]">
      <span className="mb-1 block text-[10px] uppercase tracking-[0.16em] text-[var(--muted-foreground)] sm:text-xs">
        Focus employee
      </span>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            className="h-8 w-full items-center justify-between gap-1.5 rounded-xl border border-white/10 bg-[var(--field)] px-2.5 text-left text-[10px] font-normal shadow-none sm:gap-2.5 sm:px-3 sm:text-xs"
            type="button"
            variant="outline"
          >
            <span className="min-w-0 truncate">{focusEmployee?.name || "My workspace"}</span>
            <span className="hidden shrink-0 text-[9px] text-[var(--muted-foreground)] xl:inline">
              {focusEmployee ? formatRole(focusEmployee.role) : "Default"}
            </span>
          </Button>
        </PopoverTrigger>
        <PopoverContent
          align="end"
          className="w-[min(92vw,380px)] border-white/10 bg-[#07111f] p-1 text-white shadow-2xl shadow-black/60"
        >
          <Command shouldFilter={false} className="flex max-h-[min(78vh,440px)] flex-col bg-transparent text-white">
            <CommandInput
              placeholder="Search by name or email"
              value={search}
              onValueChange={setSearch}
            />
            <CommandList className="min-h-0 flex-1 overflow-y-auto">
              <CommandGroup heading="Workspace scope">
                <CommandItem
                  value="my-workspace"
                  data-checked={!focusEmployee}
                  className="text-white data-selected:bg-[var(--panel-soft-strong)] data-selected:text-white"
                  onSelect={() => chooseEmployee(null)}
                >
                  <span>My workspace</span>
                </CommandItem>
                <DataShell loading={state.loading} skeleton={<Skeleton className="mx-2 my-2 h-24" />}>
                  {state.error ? (
                    <CommandEmpty className="text-[var(--danger)]">{state.error}</CommandEmpty>
                  ) : state.data?.items?.length ? (
                    state.data.items.map((employee) => (
                      <CommandItem
                        key={employee.id}
                        value={`${employee.name} ${employee.email}`}
                        data-checked={Number(focusEmployee?.id) === Number(employee.id)}
                        className="items-start text-white data-selected:bg-[var(--panel-soft-strong)] data-selected:text-white"
                        onSelect={() => chooseEmployee(employee)}
                      >
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium">{employee.name}</p>
                          <p className="truncate text-xs text-[var(--muted-foreground)]">
                            {formatRole(employee.role)} · {employee.email}
                          </p>
                        </div>
                      </CommandItem>
                    ))
                  ) : (
                    <CommandEmpty>No accessible employees matched this search.</CommandEmpty>
                  )}
                </DataShell>
              </CommandGroup>
            </CommandList>
            <div className="border-t border-white/10 p-1.5">
              <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} compact />
            </div>
          </Command>
        </PopoverContent>
      </Popover>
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
  const [open, setOpen] = useState(false);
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
      .getEmployees({ page, pageSize: operationalPageSize, search: deferredSearch })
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
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="outline"
            className="h-9 w-full justify-between border-white/10 bg-[var(--field)] text-left font-normal text-white hover:bg-[var(--panel-soft-strong)]"
          >
            <span className="min-w-0 truncate">
              {selectedEmployee?.name || "Select employee"}
            </span>
            {selectedEmployee ? (
              <span className="shrink-0 text-xs text-[var(--accent-soft)]">
                {formatRole(selectedEmployee.role)}
              </span>
            ) : null}
          </Button>
        </PopoverTrigger>
        <PopoverContent
          align="start"
          className="w-[min(92vw,420px)] overflow-hidden border-white/10 bg-[rgba(5,17,32,0.98)] p-1 text-white shadow-2xl"
        >
          <Command shouldFilter={false} className="bg-transparent text-white">
            <CommandInput
              placeholder="Search by name or email"
              value={search}
              onValueChange={setSearch}
            />
            <CommandList
              className="max-h-[260px] overflow-y-scroll overscroll-contain pr-1 [scrollbar-width:thin]"
              onWheel={(event) => {
                event.currentTarget.scrollTop += event.deltaY;
                event.stopPropagation();
              }}
            >
              <CommandGroup heading="Employees" className="overflow-visible">
                <DataShell loading={state.loading} skeleton={<Skeleton className="mx-2 my-2 h-24" />}>
                  {state.error ? (
                    <CommandEmpty className="text-[var(--danger)]">{state.error}</CommandEmpty>
                  ) : state.data?.items?.length ? (
                    state.data.items.map((employee) => (
                      <CommandItem
                        key={employee.id}
                        value={`${employee.name} ${employee.email}`}
                        data-checked={Number(selectedEmployee?.id) === Number(employee.id)}
                        className="items-start text-white data-selected:bg-[var(--panel-soft-strong)] data-selected:text-white"
                        onSelect={() => {
                          onSelect(compactEmployee(employee));
                          setOpen(false);
                        }}
                      >
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium">{employee.name}</p>
                          <p className="truncate text-xs text-[var(--muted-foreground)]">
                            {formatRole(employee.role)} · {employee.email}
                          </p>
                        </div>
                      </CommandItem>
                    ))
                  ) : (
                    <CommandEmpty>No matching employees were returned.</CommandEmpty>
                  )}
                </DataShell>
              </CommandGroup>
            </CommandList>
            <div className="border-t border-white/10 p-1.5">
              <Pager page={page} setPage={setPage} totalPages={state.data?.totalPages || 1} compact />
            </div>
          </Command>
        </PopoverContent>
      </Popover>
    </Field>
  );
}

function EmptyState({ action, description, title }) {
  return (
    <Card className="border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl">
      <CardContent className="px-4 py-5 sm:px-6 sm:py-8">
        <Empty className="border-white/10 bg-[var(--panel-soft)]">
          <EmptyHeader>
            <EmptyMedia variant="icon" className="bg-[var(--panel-soft-strong)] text-white">
              <CheckCircle2 />
            </EmptyMedia>
            <EmptyTitle className="text-white">{title}</EmptyTitle>
            <EmptyDescription className="text-slate-400">{description}</EmptyDescription>
          </EmptyHeader>
          {action ? <EmptyContent>{action}</EmptyContent> : null}
        </Empty>
      </CardContent>
    </Card>
  );
}

function OperationalCue({ items }) {
  return (
    <Card className="hidden w-full max-w-[1280px] border-white/8 bg-[linear-gradient(135deg,rgba(18,86,215,0.16),transparent_44%),var(--panel-soft)] shadow-none sm:block" size="sm">
      <CardContent className="grid grid-cols-3 divide-x divide-white/10 p-0">
        {items.map((item) => {
        const Icon = item.icon;
        return (
          <div key={item.label} className="flex min-w-0 items-center gap-2.5 px-3 py-2.5">
              <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-xl border border-[rgba(59,179,255,0.22)] bg-[rgba(18,86,215,0.16)] text-blue-100">
                <Icon className="h-4 w-4" />
              </div>
              <div className="min-w-0">
                <p className="truncate text-xs font-medium text-white">{item.label}</p>
                <p className="truncate text-[10px] text-slate-400">{item.description}</p>
              </div>
          </div>
        );
      })}
      </CardContent>
    </Card>
  );
}

function StatusPill({ children, tone = "neutral" }) {
  const toneClassName = {
    accent: "border-blue-400/20 bg-blue-500/12 text-blue-200",
    danger: "border-red-400/20 bg-red-500/12 text-red-200",
    neutral: "border-white/10 bg-white/6 text-slate-300",
    success: "border-emerald-400/20 bg-emerald-500/12 text-emerald-200",
    warning: "border-amber-300/25 bg-amber-400/12 text-amber-100",
  }[tone];

  return (
    <Badge variant="outline" className={cn("rounded-md px-1.5 py-0.5 text-[10px] font-medium sm:px-2 sm:text-xs", toneClassName)}>
      {children}
    </Badge>
  );
}

function Pager({
  controls = null,
  page,
  pageSize,
  setPage,
  setPageSize,
  totalPages,
  compact = false,
  className = "",
}) {
  const hasPageSize = pageSize && setPageSize;

  if ((!totalPages || totalPages <= 1) && !hasPageSize && !controls) {
    return null;
  }

  const normalizedTotalPages = Math.max(1, totalPages || 1);

  return (
    <div
      className={cn(
        "flex w-full flex-row items-center justify-between gap-3 rounded-lg border border-white/10 bg-[var(--panel)] px-2 py-2 text-slate-400 sm:gap-6",
        compact ? "sm:px-2 sm:py-2" : "sm:px-3 sm:py-2.5",
        className
      )}
    >
      <Pagination className="min-w-0 flex-1 text-[9px] sm:text-sm">
        <PaginationContent className="w-full flex-nowrap justify-between gap-0.5 sm:justify-start sm:gap-2">
          <PaginationItem className="min-w-0 flex-1 sm:flex-none">
            <Button
              variant="ghost"
              size="sm"
              className="h-6 w-full px-1.5 text-[9px] text-slate-300 hover:bg-[var(--panel-soft)] hover:text-white sm:w-auto sm:px-2.5 sm:text-xs"
              type="button"
              onClick={() => setPage((current) => Math.max(1, current - 1))}
              disabled={page <= 1}
            >
              <ChevronLeft className="h-3 w-3 sm:h-4 sm:w-4" />
              <span className="max-[420px]:hidden">Prev</span>
            </Button>
          </PaginationItem>
          <PaginationItem className="shrink-0">
            <span className="block whitespace-nowrap px-1 text-center text-[9px] uppercase tracking-[0.1em] text-slate-500 sm:px-2 sm:text-left sm:text-xs sm:tracking-[0.14em]">
              <span className="hidden sm:inline">Page </span>
              {page}/{normalizedTotalPages}
            </span>
          </PaginationItem>
          <PaginationItem className="min-w-0 flex-1 sm:flex-none">
            <Button
              variant="ghost"
              size="sm"
              className="h-6 w-full px-1.5 text-[9px] text-slate-300 hover:bg-[var(--panel-soft)] hover:text-white sm:w-auto sm:px-2.5 sm:text-xs"
              type="button"
              onClick={() => setPage((current) => Math.min(normalizedTotalPages, current + 1))}
              disabled={page >= normalizedTotalPages}
            >
              <span className="max-[420px]:hidden">Next</span>
              <ChevronRight className="h-3 w-3 sm:h-4 sm:w-4" />
            </Button>
          </PaginationItem>
        </PaginationContent>
      </Pagination>
      {controls || hasPageSize ? (
        <div className="flex shrink-0 items-center justify-end gap-2 sm:gap-3">
          {controls}
          {hasPageSize ? (
            <>
              <span className="max-[430px]:hidden text-[9px] uppercase tracking-[0.12em] text-slate-500 sm:text-[10px]">
                Rows
              </span>
              <PageSizeSelect pageSize={pageSize} setPage={setPage} setPageSize={setPageSize} />
            </>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}

function PageSizeSelect({ pageSize, setPage, setPageSize }) {
  return (
    <SelectField
      className="h-7 w-[68px] border-white/10 px-2 text-xs"
      value={String(pageSize)}
      onChange={(event) => {
        setPageSize(Number(event.target.value));
        setPage?.(1);
      }}
    >
      {pageSizeOptions.map((option) => (
        <option key={option} value={option}>
          {option}
        </option>
      ))}
    </SelectField>
  );
}

function SortSelect({ className, options, setPage, setSort, sort }) {
  return (
    <SelectField
      className={cn("h-8 w-full text-xs sm:w-[150px]", className)}
      value={`${sort.sortBy || ""}:${sort.sortDirection || "desc"}`}
      onChange={(event) => {
        const [sortBy, sortDirection] = event.target.value.split(":");
        setSort({ sortBy, sortDirection });
        setPage?.(1);
      }}
    >
      {options.map((option) => (
        <option key={`${option.sortBy}:${option.sortDirection}`} value={`${option.sortBy}:${option.sortDirection}`}>
          {option.label}
        </option>
      ))}
    </SelectField>
  );
}

function TableCard({ children, description, title, action, tooltip, className }) {
  return (
    <Card
      className={cn(
        "relative min-w-0 overflow-hidden border-white/10 bg-[linear-gradient(135deg,rgba(18,86,215,0.12),transparent_34%),var(--panel)] shadow-xl backdrop-blur-xl before:absolute before:inset-x-0 before:top-0 before:h-px before:bg-gradient-to-r before:from-transparent before:via-[rgba(59,179,255,0.55)] before:to-transparent",
        className
      )}
    >
      <CardHeader className="px-3 pb-0 md:px-4">
        <div className="flex flex-col gap-2 md:flex-row md:items-start md:justify-between">
          <div className="space-y-1">
            <div className="flex items-center gap-1.5">
              <CardTitle className="text-sm text-white sm:text-base">{title}</CardTitle>
              {tooltip ? <InfoTooltip content={tooltip} /> : null}
            </div>
            {description ? <CardDescription className="text-slate-400">{description}</CardDescription> : null}
          </div>
          {action ? <div className="min-w-0 md:shrink-0">{action}</div> : null}
        </div>
      </CardHeader>
      <CardContent className="min-w-0 space-y-3 px-3 py-3 md:px-4 md:py-4">{children}</CardContent>
    </Card>
  );
}

function DetailSection({ action, children, description, title, tooltip }) {
  return (
    <Card className="min-w-0 border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl">
      <CardHeader className="px-3 pb-0 md:px-4">
        <div className="flex flex-col gap-2 md:flex-row md:items-start md:justify-between">
          <div className="space-y-1">
            <div className="flex items-center gap-1.5">
              <CardTitle className="text-sm text-white sm:text-base">{title}</CardTitle>
              {tooltip ? <InfoTooltip content={tooltip} /> : null}
            </div>
            {description ? <CardDescription className="text-slate-400">{description}</CardDescription> : null}
          </div>
          {action ? <div className="min-w-0 md:shrink-0">{action}</div> : null}
        </div>
      </CardHeader>
      <CardContent className="min-w-0 space-y-3 px-3 py-3 md:px-4 md:py-4">{children}</CardContent>
    </Card>
  );
}

function RowTable({ columns, rows, emptyMessage = "No rows returned." }) {
  return (
    <div className="overflow-hidden rounded-xl border border-white/10 bg-[var(--panel-soft)]">
      <Table>
        <TableHeader>
          <TableRow className="border-white/10 hover:bg-transparent">
            {columns.map((column) => (
              <TableHead
                key={typeof column === "string" ? column : column.label}
                className={cn(
                  "h-8 bg-[var(--panel-soft-strong)] px-3 text-[10px] uppercase tracking-[0.14em] text-slate-400 sm:h-9 sm:text-[11px] sm:tracking-[0.18em]",
                  typeof column === "string" ? "" : column.className
                )}
              >
                {typeof column === "string" || !column.onSort ? (
                  typeof column === "string" ? column : column.label
                ) : (
                  <button
                    type="button"
                    className="inline-flex items-center gap-1 text-left uppercase tracking-[inherit] text-inherit hover:text-white"
                    onClick={column.onSort}
                  >
                    {column.label}
                    {column.sortDirection ? (
                      <ChevronDown
                        className={cn(
                          "h-3 w-3 transition-transform",
                          column.sortDirection === "asc" && "rotate-180"
                        )}
                      />
                    ) : (
                      <ArrowUpDown className="h-3 w-3 opacity-60" />
                    )}
                  </button>
                )}
              </TableHead>
            ))}
          </TableRow>
        </TableHeader>
        <TableBody>
          {rows.length ? (
            rows
          ) : (
            <TableRow className="border-white/10 hover:bg-transparent">
              <TableCell colSpan={columns.length} className="px-3 py-6 text-center text-xs text-slate-400 sm:py-8 sm:text-sm">
                {emptyMessage}
              </TableCell>
            </TableRow>
          )}
        </TableBody>
      </Table>
    </div>
  );
}

function StatusBadge({ status }) {
  const label = formatLeadStatus(status);
  const tone =
    label === "Won" ? "success" : label === "Lost" ? "danger" : label === "Qualified" ? "accent" : "neutral";

  return <StatusPill tone={tone}>{label}</StatusPill>;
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

function RowActionMenu({ items }) {
  const visibleItems = items.filter(Boolean);
  const defaultIcons = {
    Complete: CheckCircle2,
    Deactivate: UserX,
    Delete: Trash2,
    Detail: ArrowRight,
    Details: ArrowRight,
    Download,
    Edit: Pencil,
    Focus: Target,
    Refresh: RefreshCw,
  };

  if (!visibleItems.length) {
    return null;
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="icon-xs" className="text-slate-300 hover:bg-[var(--panel-soft)] hover:text-white">
          <MoreHorizontal className="h-4 w-4" />
          <span className="sr-only">Open actions</span>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-[11rem] border-white/10 bg-[var(--panel)] text-white">
        {visibleItems.map((item) => (
          <DropdownMenuItem
            key={item.label}
            onClick={item.onSelect}
            className={
              item.destructive
                ? "cursor-pointer gap-2 text-red-200 focus:bg-red-500/15 focus:text-red-100"
                : "cursor-pointer gap-2 text-slate-200 focus:bg-[rgba(18,86,215,0.18)] focus:text-white"
            }
          >
            {item.icon
              ? item.icon
              : defaultIcons[item.label]
                ? (() => {
                    const Icon = defaultIcons[item.label];
                    return <Icon className={cn("h-3.5 w-3.5", item.destructive && "text-red-400")} />;
                  })()
                : null}
            {item.label}
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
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
  const [leadTrendPage, setLeadTrendPage] = useState(1);
  const [revenueGrouping, setRevenueGrouping] = useState("salesRep");
  const [revenueGroupingPage, setRevenueGroupingPage] = useState(1);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    const range = workspace.dashboardRange;
    const startDate = daysAgo(range);
    const endDate = new Date().toISOString();
    const commonRange = { endDate, startDate };
    const allTimeRange = { endDate, startDate: new Date(0).toISOString() };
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
    const focusedManagerId =
      focusEmployee?.role === "SalesManager" ? focusEmployee.id : null;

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

    async function getAllTimeEarnings() {
      const employeeId =
        currentRole === "SalesRep"
          ? currentUser.employeeId
          : focusEmployee?.id || (currentRole === "SalesManager" ? currentUser.employeeId : null);
      const role =
        currentRole === "SalesRep"
          ? "SalesRep"
          : focusEmployee?.role || (currentRole === "SalesManager" ? "SalesManager" : null);

      if (!employeeId || !role) {
        return 0;
      }

      if (role === "SalesRep") {
        const rows = await api
          .getRevenueBySalesRep({ ...allTimeRange, salesRepId: employeeId })
          .catch(() => []);
        return rows.reduce((total, row) => total + Number(row.revenue || 0), 0);
      }

      if (role === "SalesManager") {
        const rows = await api
          .getRevenueBySalesManager({ ...allTimeRange, managerId: employeeId })
          .catch(() => []);
        return rows.reduce((total, row) => total + Number(row.revenue || 0), 0);
      }

      return 0;
    }

    const ordersQuery =
      currentRole === "SalesRep"
        ? { page: 1, pageSize: 1, salesRepId: currentUser.employeeId }
        : focusEmployee?.role === "SalesRep"
          ? { page: 1, pageSize: 1, salesRepId: focusEmployee.id }
          : currentRole === "SalesManager"
            ? { page: 1, pageSize: 1, managerId: currentUser.employeeId }
            : focusEmployee?.role === "SalesManager"
              ? { page: 1, pageSize: 1, managerId: focusEmployee.id }
              : { page: 1, pageSize: 1 };

    Promise.all([
      api.getOrders(ordersQuery),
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
      currentRole === "Admin"
        ? api.getRevenueBySalesRep(commonRange).catch(() => [])
        : currentRole === "SalesManager"
          ? api.getRevenueBySalesRep({ ...commonRange, managerId: currentUser.employeeId }).catch(() => [])
          : Promise.resolve([]),
      focusedSalesRepId
        ? api.getDailyLoggedLeads({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => [])
        : focusedManagerId
          ? api.getDailyLoggedLeads({ ...commonRange, managerId: focusedManagerId }).catch(() => [])
        : currentRole === "Admin"
          ? api.getDailyLoggedLeads(commonRange).catch(() => [])
          : currentRole === "SalesManager"
            ? getManagerDailyLeads()
            : Promise.resolve([]),
      currentRole === "Admin" && focusedSalesRepId
        ? api.getMonthlyLoggedLeads({ ...commonRange, salesRepId: focusedSalesRepId }).catch(() => [])
        : currentRole === "Admin" && focusedManagerId
          ? api.getMonthlyLoggedLeads({ ...commonRange, managerId: focusedManagerId }).catch(() => [])
        : currentRole === "Admin"
          ? api.getMonthlyLoggedLeads(commonRange).catch(() => [])
          : Promise.resolve([]),
      currentRole === "Admin" ? api.getAverageFollowUpsUntilDecision().catch(() => null) : Promise.resolve(null),
      currentRole === "Admin" ? api.getLastMonthSummary().catch(() => null) : Promise.resolve(null),
      scopedEmployeeId ? api.getCommissionPreview(scopedEmployeeId).catch(() => null) : Promise.resolve(null),
      getAllTimeEarnings(),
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
          allTimeEarnings,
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
              allTimeEarnings,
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
    workspace.dataRefreshTick,
    workspace.dashboardRange,
  ]);

  useEffect(() => {
    setLeadTrendPage(1);
    setRevenueGroupingPage(1);
  }, [focusEmployee?.id, workspace.dashboardRange, currentRole]);

  const commissionProgress = getCommissionProgress(state.data?.commission);

  const stats = state.data
    ? [
        {
          icon: ShoppingCart,
          label: "Orders",
          value: state.data.orderTotal,
          meta: "Accessible order book",
          tooltip:
            currentRole === "SalesRep"
              ? null
              : "Number of orders accessible under the currently focused employee scope.",
        },
        { icon: BriefcaseBusiness, label: "Products", value: state.data.productTotal, meta: "Catalog rows available" },
        { icon: Building2, label: "Companies", value: state.data.companyTotal, meta: "Accounts in the system" },
        { icon: PhoneOff, label: "No-call", value: state.data.noCallTotal, meta: "Protected entries" },
        ...(currentRole === "Admin"
          ? [
              {
                icon: ClipboardList,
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
  const effectiveScopeRole =
    currentRole === "SalesRep"
      ? "SalesRep"
      : focusEmployee?.role || (currentRole === "SalesManager" ? "SalesManager" : "Admin");
  const isManagerScope = effectiveScopeRole === "SalesManager";
  const isAdminFocusScope =
    currentRole === "Admin" && (!focusEmployee || focusEmployee.role === "Admin");
  const showCurrentScopePlaceholder = isAdminFocusScope;
  const timeWindowTooltip = "Values in this card are calculated from the selected Time window.";
  const leadTrendTooltip =
    "Lead trend depends on the selected Time window and the number of leads accessible to the focused employee. When a manager is focused, this aggregates subordinate sales rep leads.";
  const scopeMetrics = [
    { label: "All-time earnings", value: formatMoney(state.data?.allTimeEarnings || 0) },
    { label: "Monthly revenue", value: formatMoney(state.data?.commission?.totalRevenue || 0) },
    { label: "Commission", value: formatMoney(state.data?.commission?.commission || 0) },
    { label: "Rate", value: formatPercent(state.data?.commission?.commissionRatePercent || 0) },
    ...(!isManagerScope
      ? [
          { label: "Active leads", value: state.data?.leadCount || 0 },
          { label: "Pending follow-ups", value: state.data?.pendingCount || 0 },
        ]
      : []),
  ];
  const revenueGroupingOptions = state.data
    ? [
        ...(currentRole === "Admin" || currentRole === "SalesManager"
          ? [
              {
                label: "Sales rep",
                value: "salesRep",
                items: state.data.revenueByRep,
                labelKey: "label",
                valueKey: "revenue",
              },
            ]
          : []),
        ...(currentRole === "Admin"
          ? [
              {
                label: "Sales manager",
                value: "salesManager",
                items: state.data.revenueByManager,
                labelKey: "label",
                valueKey: "revenue",
              },
              {
                label: "Company",
                value: "company",
                items: state.data.revenueByCompany.slice(0, 10),
                labelKey: "companyName",
                valueKey: "revenue",
              },
              {
                label: "Product",
                value: "product",
                items: state.data.highestGrossingProducts.slice(0, 5),
                labelKey: "productName",
                valueKey: "revenue",
              },
              {
                label: "Industry",
                value: "industry",
                items: state.data.revenueByIndustry,
                labelKey: "industry",
                labelFormatter: formatIndustry,
                valueKey: "revenue",
              },
            ]
          : []),
      ]
    : [];
  const selectedRevenueGrouping =
    revenueGroupingOptions.find((option) => option.value === revenueGrouping) ||
    revenueGroupingOptions[0] ||
    null;

  useEffect(() => {
    if (
      revenueGroupingOptions.length &&
      !revenueGroupingOptions.some((option) => option.value === revenueGrouping)
    ) {
      setRevenueGrouping(revenueGroupingOptions[0].value);
    }
  }, [revenueGrouping, revenueGroupingOptions]);

  useEffect(() => {
    setRevenueGroupingPage(1);
  }, [revenueGrouping]);

  const dashboardCardCount =
    1 + 2 + (selectedRevenueGrouping ? 1 : 0);
  const dashboardGridWidthClassName =
    dashboardCardCount === 4
      ? "max-w-[1180px]"
      : dashboardCardCount === 3
        ? "max-w-[1120px]"
        : "max-w-[760px]";

  return (
    <Page
      title="Revenue, pipeline, and team health"
      description={state.data?.focusName || focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
      action={
        <div className="flex flex-col gap-2 md:flex-row md:items-end">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
          <label className="w-full max-w-[150px] md:min-w-[120px] md:max-w-[140px]">
            <span className="mb-1 block text-[9px] uppercase tracking-[0.12em] text-[var(--muted-foreground)]">
              Time window
            </span>
            <SelectField
              className="h-7 text-[9px] md:h-8 md:text-[10px]"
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
            <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">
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
            <StatsGrid items={stats} contentClassName={dashboardGridWidthClassName} />
            <div
              className={cn(
                "grid w-full gap-4",
                dashboardCardCount === 4
                  ? "xl:grid-cols-4"
                  : dashboardCardCount === 3
                    ? "mx-auto max-w-[1120px] xl:grid-cols-3"
                    : "mx-auto max-w-[760px] xl:grid-cols-2"
              )}
            >
              <DashboardCurrentScopeCard
                commissionProgress={commissionProgress}
                currentRole={currentRole}
                dueToday={state.data.dueToday}
                focusName={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
                isManagerScope={isManagerScope}
                metrics={scopeMetrics}
                placeholder={showCurrentScopePlaceholder}
              />
              <LeadTrendCard
                leadTrendPage={leadTrendPage}
                rows={state.data.dailyLeads || []}
                setLeadTrendPage={setLeadTrendPage}
                tooltip={leadTrendTooltip}
              />
              <DashboardLeaderboardCard
                rows={state.data.leaderboard || []}
              />
              {selectedRevenueGrouping ? (
                <RevenueGroupingCard
                  grouping={selectedRevenueGrouping}
                  page={revenueGroupingPage}
                  groupingValue={selectedRevenueGrouping.value}
                  options={revenueGroupingOptions}
                  setPage={setRevenueGroupingPage}
                  setGroupingValue={setRevenueGrouping}
                  tooltip={timeWindowTooltip}
                />
              ) : null}
            </div>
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
  workspace,
}) {
  const [state, setState] = useState({
    employees: [],
    error: "",
    loading: true,
    totalCount: 0,
    totalPages: 1,
  });
  const [managerState, setManagerState] = useState({ employees: [], loading: true });
  const [savingId, setSavingId] = useState(null);
  const [products, setProducts] = useState([]);
  const [productsLoading, setProductsLoading] = useState(false);
  const [assignedManagerSelections, setAssignedManagerSelections] = useState({});
  const [assignedProductSelections, setAssignedProductSelections] = useState({});
  const [deactivationMember, setDeactivationMember] = useState(null);
  const [deactivationTargetManagerId, setDeactivationTargetManagerId] = useState("");
  const [deactivationQueued, setDeactivationQueued] = useState(false);
  const [deactivatingId, setDeactivatingId] = useState(null);
  const [editingMember, setEditingMember] = useState(null);
  const [refreshTick, setRefreshTick] = useState(0);
  const [selectedManagerId, setSelectedManagerId] = useState("");
  const [teamPage, setTeamPage] = useState(1);
  const [teamPageSize, setTeamPageSize] = useState(operationalPageSize);
  const [teamSort, setTeamSort] = useState({ sortBy: "Name", sortDirection: "asc" });
  const navigate = useNavigate();

  const managerChoices =
    currentRole === "Admin" ? managerState.employees : [me].filter(Boolean);

  const loadTeamData = async (targetPage = teamPage) => {
    if (currentRole === "Admin" && !selectedManagerId) {
      const empty = { items: [], totalCount: 0, totalPages: 1 };
      setState({ employees: [], error: "", loading: false, totalCount: 0, totalPages: 1 });
      return empty;
    }

    const data = await api.getEmployees({
      managerId: currentRole === "Admin" ? selectedManagerId : null,
      page: targetPage,
      pageSize: teamPageSize,
      ...getSortParams(teamSort),
    });

    setState({
      employees: (data.items || []).map(normalizeEmployee).filter(Boolean),
      error: "",
      loading: false,
      totalCount: data.totalCount || 0,
      totalPages: data.totalPages || 1,
    });

    return data;
  };

  useEffect(() => {
    if (currentRole !== "Admin") {
      setManagerState({ employees: [], loading: false });
      return undefined;
    }

    let active = true;
    setManagerState((current) => ({ ...current, loading: true }));

    api
      .getEmployees({
        page: 1,
        pageSize: operationalPageSize,
        role: "SalesManager",
        sortBy: "Name",
        sortDirection: "asc",
      })
      .then((data) => {
        if (active) {
          setManagerState({
            employees: (data.items || []).map(normalizeEmployee).filter(Boolean),
            loading: false,
          });
        }
      })
      .catch(() => {
        if (active) {
          setManagerState({ employees: [], loading: false });
        }
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, refreshTick]);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true }));

    loadTeamData()
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          employees: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
          totalCount: 0,
          totalPages: 1,
        });
      });

    return () => {
      active = false;
    };
  }, [api, currentRole, refreshTick, selectedManagerId, teamPage, teamPageSize, teamSort]);

  async function loadProductOptions() {
    if (products.length || productsLoading) {
      return;
    }

    setProductsLoading(true);
    try {
      const data = await api.getProducts({
        page: 1,
        pageSize: operationalPageSize,
        sortBy: "Name",
        sortDirection: "asc",
      });
      setProducts(data.items || []);
    } catch {
      setProducts([]);
    } finally {
      setProductsLoading(false);
    }
  }
  const deactivationTargetManagers = useMemo(
    () =>
      managerChoices.filter(
        (manager) => Number(manager.id) !== Number(deactivationMember?.id)
      ),
    [deactivationMember?.id, managerChoices]
  );

  useEffect(() => {
    if (currentRole === "Admin" && managerChoices.length && !selectedManagerId) {
      setSelectedManagerId(String(managerChoices[0].id));
    }
  }, [currentRole, managerChoices, selectedManagerId]);

  useEffect(() => {
    if (deactivationMember?.role !== "SalesManager") {
      setDeactivationTargetManagerId("");
      setDeactivationQueued(false);
      return;
    }

    setDeactivationTargetManagerId((current) =>
      current && Number(current) !== Number(deactivationMember.id)
        ? current
        : String(deactivationTargetManagers[0]?.id || "")
    );
  }, [deactivationMember, deactivationTargetManagers]);

  const selectedManager =
    currentRole === "Admin"
      ? managerChoices.find((manager) => String(manager.id) === String(selectedManagerId)) || managerChoices[0] || null
      : me || null;

  const selectedMembers = state.employees.filter((item) => item.role === "SalesRep");
  const pagedMembers = selectedMembers;
  const teamTotalPages = state.totalPages || 1;
  const deactivationManagedCount =
    deactivationMember?.role === "SalesManager"
      ? Number(deactivationMember.id) === Number(selectedManager?.id)
        ? state.totalCount
        : 0
      : 0;
  const getSelectedProductId = (member) => {
    if (assignedProductSelections[member.id] != null) {
      return assignedProductSelections[member.id];
    }

    if (member.currentProductId) {
      return String(member.currentProductId);
    }

    const matchedProduct = products.find((item) => item.name === member.currentProductName);
    return matchedProduct ? String(matchedProduct.id) : "";
  };

  const getProductOptions = (member) => {
    const selectedProductId = getSelectedProductId(member);
    const options = [...products];
    const hasSelectedProduct = options.some(
      (product) => String(product.id) === String(selectedProductId)
    );

    if (!hasSelectedProduct && selectedProductId && member.currentProductName) {
      options.unshift({
        id: selectedProductId,
        name: member.currentProductName,
      });
    }

    return options;
  };

  const getSelectedManagerId = (member) => {
    if (assignedManagerSelections[member.id] != null) {
      return assignedManagerSelections[member.id];
    }

    return String(member.managerId || managerChoices[0]?.id || "");
  };

  const focusMember = (member) => {
    setWorkspace((current) => ({
      ...current,
      focusEmployee: compactEmployee(member),
      focusEmployeeId: member.id,
    }));
    navigate("/dashboard");
  };

  const saveAssignments = async (member) => {
    const productId = Number(getSelectedProductId(member));
    const selectedProduct =
      products.find((item) => Number(item.id) === productId) || null;

    setSavingId(member.id);
    try {
      if (currentRole === "Admin") {
        const managerId = Number(getSelectedManagerId(member));
        if (managerId && Number(member.managerId) !== managerId) {
          await api.assignEmployeeManager(member.id, managerId);
        }
        setAssignedManagerSelections((current) => ({
          ...current,
          [member.id]: String(managerId),
        }));
      }

      await api.assignEmployeeProduct(member.id, productId);
      setAssignedProductSelections((current) => ({
        ...current,
        [member.id]: selectedProduct ? String(selectedProduct.id) : "",
      }));
      setRefreshTick((current) => current + 1);
      setEditingMember(null);
      toast.show("Current product updated.");
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setSavingId(null);
    }
  };

  const openDeactivation = (member) => {
    setDeactivationQueued(false);
    setDeactivationMember(member);
  };

  const refreshTeamForDeactivation = async () => {
    try {
      setState((current) => ({ ...current, loading: true }));
      await loadTeamData();
      toast.show("Team state refreshed.");
    } catch (error) {
      setState((current) => ({
        ...current,
        error: error instanceof Error ? error.message : String(error),
        loading: false,
      }));
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  };

  const queueManagerReassignment = async () => {
    if (!deactivationMember?.id || !deactivationTargetManagerId) {
      toast.show("Select a target manager before reassigning.", "danger");
      return;
    }

    setSavingId(deactivationMember.id);
    try {
      await api.reassignEmployees(deactivationMember.id, Number(deactivationTargetManagerId));
      setDeactivationQueued(true);
      toast.show("Reassignment job queued. Refresh until this manager has no direct reports.");
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setSavingId(null);
    }
  };

  const deactivateEmployee = async (member) => {
    setDeactivatingId(member.id);
    try {
      await api.deactivateEmployee(member.id);
      const deactivatedFocusedEmployee =
        Number(workspace?.focusEmployeeId) === Number(member.id);

      if (deactivatedFocusedEmployee) {
        setWorkspace((current) =>
          Number(current.focusEmployeeId) === Number(member.id)
            ? clearWorkspaceFocus(current, true)
            : current
        );
        navigate("/dashboard");
      }

      setDeactivationMember(null);
      setRefreshTick((current) => current + 1);
      toast.show(`${member.name} deactivated.`);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDeactivatingId(null);
    }
  };

  const activeEditingMember =
    editingMember &&
    (state.employees.find((employee) => Number(employee.id) === Number(editingMember.id)) ||
      editingMember);

  return (
    <Page
      title="Team"
      description="Reporting lines and coverage"
    >
      <DataShell
        loading={state.loading || managerState.loading}
        skeleton={<Skeleton className="h-[420px]" />}
      >
        {state.error ? (
          <EmptyState title="Team unavailable" description={state.error} />
        ) : (
          <div className="space-y-4">
            <OperationalCue
              items={[
                { label: "Manager scope", description: "Select reporting line", icon: Users },
                { label: "Assignments", description: "Edit product coverage", icon: BriefcaseBusiness },
                { label: "Focus", description: "Jump to team metrics", icon: LayoutDashboard },
              ]}
            />
            <TableCard
              title="Reporting lines"
              description={
                selectedManager
                  ? `${selectedManager.name} · ${state.totalCount} subordinate rep(s)`
                  : "Select a manager to review subordinate coverage"
              }
              className="w-full max-w-[1280px] border-white/8 shadow-none"
              action={
                <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
                  {currentRole === "Admin" ? (
                    <SelectField
                      className="h-8 w-full text-xs sm:w-[240px]"
                      value={selectedManager?.id ? String(selectedManager.id) : ""}
                      onChange={(event) => {
                        setSelectedManagerId(event.target.value);
                        setTeamPage(1);
                      }}
                    >
                      {managerChoices.map((manager) => (
                        <option key={manager.id} value={manager.id}>
                          {manager.name}
                        </option>
                      ))}
                    </SelectField>
                  ) : null}
                  {selectedManager ? (
                    <RowActionMenu
                      items={[
                        {
                          label: "Focus manager",
                          icon: <Target className="h-3.5 w-3.5" />,
                          onSelect: () => {
                            setWorkspace((current) => ({
                              ...current,
                              focusEmployee: compactEmployee(selectedManager),
                              focusEmployeeId: selectedManager.id,
                            }));
                            navigate("/dashboard");
                          },
                        },
                        currentRole === "Admin"
                          ? {
                              label: "Deactivate",
                              destructive: true,
                              icon: <UserX className="h-3.5 w-3.5" />,
                              onSelect: () => openDeactivation(selectedManager),
                            }
                          : null,
                      ]}
                    />
                  ) : null}
                </div>
              }
            >
              {state.loading ? (
                <DataShell loading skeleton={<Skeleton className="h-[420px]" />} />
              ) : selectedMembers.length ? (
                <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
                  <div className="grid grid-cols-2 gap-1.5 sm:hidden">
                    {pagedMembers.map((member) => (
                      <Card key={member.id} className="border-white/10 bg-[var(--panel-soft)]">
                        <CardContent className="space-y-1.5 p-2">
                          <div className="flex items-center gap-2">
                            <Avatar size="sm" className="size-7 after:border-white/10">
                              <AvatarFallback className="bg-white/7 text-[10px] font-semibold text-white">
                                {initials(member.name)}
                              </AvatarFallback>
                            </Avatar>
                            <div className="min-w-0">
                              <p className="truncate text-[11px] font-medium text-white">{member.name}</p>
                              <p className="text-[10px] text-[var(--muted-foreground)]">{formatRole(member.role)}</p>
                            </div>
                          </div>
                          <div className="space-y-0.5 text-[10px] text-[var(--muted-foreground)]">
                            <p className="truncate">{member.email}</p>
                            <p className="truncate">
                              {products.find((item) => String(item.id) === getSelectedProductId(member))?.name ||
                                member.currentProductName ||
                                "No product"}
                            </p>
                          </div>
                          <div className="flex gap-1">
                            {currentRole === "Admin" || currentRole === "SalesManager" ? (
                              <Button
                                className="h-6 flex-1 px-2 text-[9px] font-medium text-slate-200 shadow-none hover:bg-[var(--panel-soft-strong)] hover:text-white"
                                size="xs"
                                variant="secondary"
                                type="button"
                                onClick={() => {
                                  setEditingMember(member);
                                  loadProductOptions();
                                }}
                              >
                                Edit
                              </Button>
                            ) : null}
                            <Button
                              className="h-6 flex-1 px-2 text-[9px] font-medium text-slate-200 shadow-none hover:bg-[var(--panel-soft-strong)] hover:text-white"
                              size="xs"
                              variant="secondary"
                              onClick={() => focusMember(member)}
                              type="button"
                            >
                              Focus
                            </Button>
                            {currentRole === "Admin" ? (
                              <Button
                                className="h-6 px-2 text-[9px] font-medium"
                                size="xs"
                                variant="destructive"
                                onClick={() => openDeactivation(member)}
                                type="button"
                              >
                                <UserX className="h-3 w-3" />
                              </Button>
                            ) : null}
                          </div>
                        </CardContent>
                      </Card>
                    ))}
                  </div>
                  <div className="hidden sm:block">
                    <RowTable
                      columns={[
                        sortableColumn("Sales rep", "Name", teamSort, setTeamSort, setTeamPage),
                        "Email",
                        "Current product",
                        sortableColumn("Created", "CreatedAt", teamSort, setTeamSort, setTeamPage, "desc"),
                        "Actions",
                      ]}
                      rows={pagedMembers.map((member) => (
                        <TableRow key={member.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                          <TableCell className="px-3 py-3">
                            <div className="flex min-w-0 items-center gap-2">
                              <Avatar size="sm" className="size-8 after:border-white/10">
                                <AvatarFallback className="bg-white/7 text-[11px] font-semibold text-white">
                                  {initials(member.name)}
                                </AvatarFallback>
                              </Avatar>
                              <div className="min-w-0">
                                <p className="truncate text-sm font-medium text-white">{member.name}</p>
                                <p className="text-xs text-[var(--muted-foreground)]">{formatRole(member.role)}</p>
                              </div>
                            </div>
                          </TableCell>
                          <TableCell className="max-w-[320px] truncate px-3 py-3 text-sm text-slate-400">
                            {member.email}
                          </TableCell>
                          <TableCell className="max-w-[320px] truncate px-3 py-3 text-sm text-slate-400">
                            {products.find((item) => String(item.id) === getSelectedProductId(member))?.name ||
                              member.currentProductName ||
                              "—"}
                          </TableCell>
                          <TableCell className="px-3 py-3 text-sm text-slate-400">
                            {formatDate(member.createdAt)}
                          </TableCell>
                          <TableCell className="px-3 py-3">
                            <RowActionMenu
                              items={[
                                currentRole === "Admin" || currentRole === "SalesManager"
                                  ? {
                                      label: "Edit",
                                      onSelect: () => {
                                        setEditingMember(member);
                                        loadProductOptions();
                                      },
                                      icon: <Pencil className="h-3.5 w-3.5" />,
                                    }
                                  : null,
                                {
                                  label: "Focus",
                                  onSelect: () => focusMember(member),
                                  icon: <Target className="h-3.5 w-3.5" />,
                                },
                                currentRole === "Admin"
                                  ? {
                                      label: "Deactivate",
                                      onSelect: () => openDeactivation(member),
                                      destructive: true,
                                      icon: <UserX className="h-3.5 w-3.5" />,
                                    }
                                  : null,
                              ]}
                            />
                          </TableCell>
                        </TableRow>
                      ))}
                    />
                  </div>
                  <Pager
                    page={teamPage}
                    pageSize={teamPageSize}
                    setPage={setTeamPage}
                    setPageSize={setTeamPageSize}
                    totalPages={teamTotalPages}
                  />
                </DataShell>
              ) : (
                <EmptyState title="No subordinate reps" description="This manager has no sales reps assigned." />
              )}
            </TableCard>
            <Dialog open={Boolean(activeEditingMember)} onOpenChange={(open) => !open && setEditingMember(null)}>
            <DialogContent className="w-[min(94vw,520px)]">
              <DialogHeader>
                <DialogTitle>Edit team assignment</DialogTitle>
                <DialogDescription>
                  Update reporting and product coverage for {activeEditingMember?.name || "this employee"}.
                </DialogDescription>
              </DialogHeader>
              {activeEditingMember ? (
                <form
                  className="space-y-4"
                  onSubmit={async (event) => {
                    event.preventDefault();
                    await saveAssignments(activeEditingMember);
                  }}
                >
                  {currentRole === "Admin" ? (
                    <Field label="Assigned manager">
                      <SelectField
                        className="h-9 text-sm"
                        name="managerId"
                        onChange={(event) =>
                          setAssignedManagerSelections((current) => ({
                            ...current,
                            [activeEditingMember.id]: event.target.value,
                          }))
                        }
                        value={getSelectedManagerId(activeEditingMember)}
                      >
                        {managerChoices.map((manager) => (
                          <option key={manager.id} value={manager.id}>
                            {manager.name}
                          </option>
                        ))}
                      </SelectField>
                    </Field>
                  ) : null}
                  <Field label="Assigned product">
                    <SelectField
                      className="h-9 text-sm"
                      disabled={productsLoading}
                      name="productId"
                      onFocus={loadProductOptions}
                      onChange={(event) =>
                        setAssignedProductSelections((current) => ({
                          ...current,
                          [activeEditingMember.id]: event.target.value,
                        }))
                      }
                      value={getSelectedProductId(activeEditingMember)}
                    >
                      {getProductOptions(activeEditingMember).map((product) => (
                        <option key={product.id} value={product.id}>
                          {product.name}
                        </option>
                      ))}
                    </SelectField>
                  </Field>
                  <div className="flex justify-end gap-2">
                    <Button variant="ghost" type="button" onClick={() => setEditingMember(null)}>
                      Cancel
                    </Button>
                    <Button type="submit" disabled={savingId === activeEditingMember.id}>
                      {savingId === activeEditingMember.id ? "Saving..." : "Save changes"}
                    </Button>
                  </div>
                </form>
              ) : null}
            </DialogContent>
            </Dialog>
            <Dialog
              open={Boolean(deactivationMember)}
              onOpenChange={(open) => {
                if (!open) {
                  setDeactivationMember(null);
                  setDeactivationQueued(false);
                }
              }}
            >
              <DialogContent className="w-[min(94vw,560px)]">
                <DialogHeader>
                  <DialogTitle>Deactivate employee</DialogTitle>
                  <DialogDescription>
                    {deactivationMember
                      ? `Review access and reporting-line impact before deactivating ${deactivationMember.name}.`
                      : "Review access impact before deactivation."}
                  </DialogDescription>
                </DialogHeader>
                {deactivationMember ? (
                  <div className="space-y-4">
                    <Alert className="border-white/10 bg-[var(--panel-soft)] text-slate-200">
                      <AlertTitle className="text-white">
                        {deactivationMember.role === "SalesManager"
                          ? "Manager deactivation is blocked while reps report to them"
                          : "This removes the employee from active team workflows"}
                      </AlertTitle>
                      <AlertDescription className="text-slate-400">
                        {deactivationMember.role === "SalesManager"
                          ? `${deactivationMember.name} currently has ${deactivationManagedCount} active subordinate rep(s). Use the existing reassignment job first, then refresh this dialog.`
                          : `${deactivationMember.name} can be deactivated immediately. This removes the employee from active views; reactivation only restores the employee record, not references that may later be permanently cleaned up.`}
                      </AlertDescription>
                    </Alert>
                    {deactivationMember.role === "SalesManager" && deactivationManagedCount > 0 ? (
                      <div className="space-y-3">
                        <Field label="Reassign reports to">
                          <SelectField
                            className="h-9 text-sm"
                            value={deactivationTargetManagerId}
                            onChange={(event) => setDeactivationTargetManagerId(event.target.value)}
                          >
                            {deactivationTargetManagers.map((manager) => (
                              <option key={manager.id} value={manager.id}>
                                {manager.name}
                              </option>
                            ))}
                          </SelectField>
                        </Field>
                        <div className="flex flex-col gap-2 sm:flex-row sm:justify-end">
                          <Button
                            variant="secondary"
                            type="button"
                            onClick={refreshTeamForDeactivation}
                          >
                            <RefreshCw className="h-4 w-4" />
                            Refresh state
                          </Button>
                          <Button
                            type="button"
                            disabled={!deactivationTargetManagerId || savingId === deactivationMember.id}
                            onClick={queueManagerReassignment}
                          >
                            {savingId === deactivationMember.id
                              ? "Queueing..."
                              : deactivationQueued
                                ? "Queue again"
                                : "Reassign all reports"}
                          </Button>
                        </div>
                      </div>
                    ) : null}
                    <div className="flex flex-col gap-2 sm:flex-row sm:justify-end">
                      <Button
                        variant="ghost"
                        type="button"
                        onClick={() => {
                          setDeactivationMember(null);
                          setDeactivationQueued(false);
                        }}
                      >
                        Cancel
                      </Button>
                      <Button
                        variant="destructive"
                        type="button"
                        disabled={
                          deactivatingId === deactivationMember.id ||
                          (deactivationMember.role === "SalesManager" && deactivationManagedCount > 0)
                        }
                        onClick={() => deactivateEmployee(deactivationMember)}
                      >
                        {deactivatingId === deactivationMember.id ? "Deactivating..." : "Deactivate"}
                      </Button>
                    </div>
                  </div>
                ) : null}
              </DialogContent>
            </Dialog>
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
  workspace,
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [sort, setSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [search, setSearch] = useState(() => workspace?.pendingLeadSearch || "");
  const deferredSearch = useDeferredValue(search);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [employeeState, setEmployeeState] = useState({ employees: [], myTeam: [] });
  const [activeLead, setActiveLead] = useState(null);
  const [mobileLeadStage, setMobileLeadStage] = useState("Contacted");
  const [modal, setModal] = useState(null);
  const [confirmDeleteAllOrderItems, setConfirmDeleteAllOrderItems] = useState(false);
  const [confirmDeleteLeadOrder, setConfirmDeleteLeadOrder] = useState(false);
  const [confirmDeleteLead, setConfirmDeleteLead] = useState(false);
  const [confirmDeleteFollowUp, setConfirmDeleteFollowUp] = useState(null);
  const [confirmDeleteOrderItem, setConfirmDeleteOrderItem] = useState(null);
  const [confirmLeadStatus, setConfirmLeadStatus] = useState(null);
  const [updatingLeadStatus, setUpdatingLeadStatus] = useState(false);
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
    const params = new URLSearchParams(location.search);
    const leadSearch = params.get("search");
    const leadId = params.get("leadId");

    if (!leadSearch && !leadId) {
      return;
    }

    if (leadSearch) {
      setSearch(leadSearch);
      setPage(1);
    }

    if (leadId) {
      openLead({ id: Number(leadId) });
    }

    navigate("/leads", { replace: true });
  }, [location.search]);

  useEffect(() => {
    const pendingLeadSearch = workspace?.pendingLeadSearch;
    const pendingLeadSearchLeadId = workspace?.pendingLeadSearchLeadId;
    if (!pendingLeadSearch) {
      return;
    }

    setSearch(pendingLeadSearch);
    setPage(1);
    setWorkspace((current) =>
      current.pendingLeadSearch === pendingLeadSearch &&
      current.pendingLeadSearchLeadId === pendingLeadSearchLeadId
        ? { ...current, pendingLeadSearch: null, pendingLeadSearchLeadId: null }
        : current
    );
  }, [setWorkspace, workspace?.pendingLeadSearch, workspace?.pendingLeadSearchLeadId]);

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
        pageSize,
        search: deferredSearch.trim() || null,
        ...getSortParams(sort),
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
  }, [api, deferredSearch, page, pageSize, scope.employeeId, scope.valid, sort]);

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

  function hardDeleteLeadOrderItem(item) {
    if (activeLeadDetail?.order?.isLocked) {
      toast.show("Order is locked. Unlock it from order details before changing line items.", "danger");
      return;
    }

    if (!canMutateLeadOrderItems) {
      toast.show("Only the order owner or an admin can change order line items.", "danger");
      return;
    }

    setConfirmDeleteOrderItem(item);
  }

  async function confirmDeleteLeadOrderItemAction() {
    if (!confirmDeleteOrderItem) {
      setConfirmDeleteOrderItem(null);
      return;
    }

    try {
      await api.hardDeleteOrderItem(confirmDeleteOrderItem.id);
      toast.show("Order item deleted.");
      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
      await openLead(activeLead.base);
      setConfirmDeleteOrderItem(null);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function hardDeleteAllLeadOrderItems() {
    if (!activeLeadDetail?.order || !activeLead) {
      return;
    }

    if (activeLeadDetail.order.isLocked) {
      toast.show("Order is locked. Unlock it from order details before changing line items.", "danger");
      return;
    }

    if (!canMutateLeadOrderItems) {
      toast.show("Only the order owner or an admin can change order line items.", "danger");
      return;
    }

    if (!activeLeadDetail.orderItems.length) {
      return;
    }

    setConfirmDeleteAllOrderItems(true);
  }

  async function confirmDeleteAllLeadOrderItems() {
    if (!activeLeadDetail?.order || !activeLead || !activeLeadDetail.orderItems.length) {
      setConfirmDeleteAllOrderItems(false);
      return;
    }

    try {
      await api.hardDeleteOrderItemsByOrder(activeLeadDetail.order.id);
      toast.show("All order items deleted.");
      setConfirmDeleteAllOrderItems(false);
      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
      await openLead(activeLead.base);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  async function toggleLeadOrderLock() {
    if (!activeLeadDetail?.order || !activeLead) {
      return;
    }

    const canToggle =
      currentRole === "Admin" ||
      Number(activeLeadDetail.order.salesRepId) === Number(currentUser?.employeeId);

    if (!canToggle) {
      toast.show("Only the order owner or an admin can lock or unlock this order.", "danger");
      return;
    }

    const nextLocked = !activeLeadDetail.order.isLocked;
    try {
      await api.updateOrderLock(activeLeadDetail.order.id, nextLocked);
      toast.show(nextLocked ? "Order locked." : "Order unlocked.");
      await openLead(activeLead.base);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function softDeleteLeadOrder() {
    if (!activeLeadDetail?.order) {
      return;
    }

    if (currentRole !== "Admin") {
      toast.show("Only admins can delete orders.", "danger");
      return;
    }

    setConfirmDeleteLeadOrder(true);
  }

  async function confirmDeleteLeadOrderAction() {
    if (!activeLeadDetail?.order || !activeLead) {
      setConfirmDeleteLeadOrder(false);
      return;
    }

    try {
      await api.softDeleteOrder(activeLeadDetail.order.id);
      toast.show("Order deleted.");
      setConfirmDeleteLeadOrder(false);
      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
      await openLead(activeLead.base);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function softDeleteLead() {
    if (!activeLeadDetail) {
      return;
    }

    if (currentRole !== "Admin") {
      toast.show("Only admins can delete leads.", "danger");
      return;
    }

    setConfirmDeleteLead(true);
  }

  async function confirmDeleteLeadAction() {
    if (!activeLeadDetail) {
      setConfirmDeleteLead(false);
      return;
    }

    try {
      await api.softDeleteLead(activeLeadDetail.id);
      toast.show("Lead deleted.");
      setConfirmDeleteLead(false);
      setActiveLead(null);

      if (scope.valid) {
        const refreshed = await api.getLeadsBySalesRep(scope.employeeId, {
          page,
          pageSize,
          search: deferredSearch.trim() || null,
          ...getSortParams(sort),
        });

        if (!(refreshed.items || []).length && page > 1) {
          setPage(page - 1);
        } else {
          setState({ data: refreshed, error: "", loading: false });
        }
      }

      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function softDeleteLeadFollowUp(followup) {
    setConfirmDeleteFollowUp(followup);
  }

  async function confirmDeleteLeadFollowUpAction() {
    if (!confirmDeleteFollowUp) {
      setConfirmDeleteFollowUp(null);
      return;
    }

    try {
      await api.softDeleteFollowUp(confirmDeleteFollowUp.id);
      toast.show("Follow-up deleted.");
      await openLead(activeLead.base);
      setConfirmDeleteFollowUp(null);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function requestLeadStatusChange(nextStatusValue) {
    if (!activeLeadDetail || !activeLead) {
      return;
    }

    const currentStatus =
      leadStatuses.find((item) => item.label === activeLeadDetail.status) ||
      leadStatuses.find((item) => item.value === Number(activeLeadDetail.status));
    const nextStatus = leadStatuses.find((item) => item.value === Number(nextStatusValue));

    if (!nextStatus || nextStatus.value === currentStatus?.value) {
      return;
    }

    setConfirmLeadStatus({
      currentLabel: currentStatus?.label || activeLeadDetail.status,
      lead: activeLead.base,
      leadId: activeLeadDetail.id,
      nextLabel: nextStatus.label,
      nextValue: nextStatus.value,
    });
  }

  async function confirmLeadStatusChange() {
    if (!confirmLeadStatus) {
      setConfirmLeadStatus(null);
      return;
    }

    setUpdatingLeadStatus(true);
    try {
      await api.updateLeadStatus(confirmLeadStatus.leadId, confirmLeadStatus.nextValue);
      toast.show("Lead status updated.");
      const refreshed = await api.getLeadsBySalesRep(scope.employeeId, {
        page,
        pageSize,
        search: deferredSearch.trim() || null,
        ...getSortParams(sort),
      });
      setState({ data: refreshed, error: "", loading: false });
      const updatedLead =
        (refreshed.items || []).find((item) => item.id === confirmLeadStatus.lead.id) ||
        confirmLeadStatus.lead;
      setConfirmLeadStatus(null);
      await openLead(updatedLead);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setUpdatingLeadStatus(false);
    }
  }

  useEffect(() => {
    const pendingLeadId = workspace?.pendingLeadDetailId;
    if (!pendingLeadId) {
      return;
    }

    setWorkspace((current) =>
      Number(current.pendingLeadDetailId) === Number(pendingLeadId)
        ? { ...current, pendingLeadDetailId: null }
        : current
    );
    openLead({ id: pendingLeadId });
  }, [workspace?.pendingLeadDetailId]);

  const items = state.data?.items || [];
  const grouped = ["Contacted", "Qualified", "Won", "Lost"].map((label) => ({
    items: items.filter((lead) => lead.status === label),
    label,
  }));
  const mobileLeadGroup = grouped.find((column) => column.label === mobileLeadStage) || grouped[0];

  const canShowDeleteFollowUp = (followup) =>
    currentRole === "Admin" ||
    (currentRole === "SalesRep" &&
      (Number(currentUser.employeeId) === Number(followup.assignedTo) ||
        Number(currentUser.employeeId) === Number(followup.leadOwnerId)));
  const canMutateLeadFollowUp = (followup) =>
    currentRole === "Admin" ||
    (currentRole === "SalesRep" && Number(currentUser.employeeId) === Number(followup.assignedTo));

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
  const activeLeadStatusLabel = activeLeadDetail ? formatLeadStatus(activeLeadDetail.status) : "";
  const leadStatusLocked = ["Won", "Lost"].includes(activeLeadStatusLabel);
  const activeLeadOrderLocked = Boolean(activeLeadDetail?.order?.isLocked);
  const canToggleLeadOrderLock =
    Boolean(activeLeadDetail?.order) &&
    (currentRole === "Admin" ||
      Number(activeLeadDetail?.order?.salesRepId) === Number(currentUser?.employeeId));
  const canMutateLeadOrderItems = canToggleLeadOrderLock;

  return (
    <Page
      title="Lead workspace"
      description={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
      action={
        scope.valid && (currentRole === "SalesRep" || currentRole === "Admin") ? (
          <Tooltip>
            <TooltipTrigger asChild>
              <Button
                className="h-8 px-3 text-[11px] sm:h-9 sm:px-4"
                size="sm"
                onClick={() => setModal({ type: "create-lead" })}
              >
                <Plus className="h-4 w-4" />
                Log lead
              </Button>
            </TooltipTrigger>
            <TooltipContent sideOffset={6}>Create a lead in the current scope</TooltipContent>
          </Tooltip>
        ) : null
      }
    >
      <div className="grid w-full gap-2 xl:grid-cols-[minmax(0,1fr)_minmax(440px,520px)_minmax(0,1fr)] xl:items-center xl:gap-4">
        <div className="flex min-w-0 flex-col gap-2 sm:flex-row sm:items-center xl:justify-self-start">
          {scope.valid ? (
            <>
              <InputGroup className="h-8 w-full min-w-0 border-white/10 bg-[var(--field)] xl:max-w-[360px]">
                <InputGroupAddon>
                  <Search className="h-3.5 w-3.5" />
                </InputGroupAddon>
                <InputGroupInput
                  className="h-8 text-[11px] text-white placeholder:text-slate-500 md:h-9 md:text-sm"
                  placeholder="Search leads"
                  value={search}
                  onChange={(event) => setSearch(event.target.value)}
                />
              </InputGroup>
            </>
          ) : null}
        </div>
        <div className="flex justify-start xl:justify-center xl:justify-self-center">
          {scope.valid ? (
            <Pager
              page={page}
              pageSize={pageSize}
              setPage={setPage}
              setPageSize={setPageSize}
              totalPages={state.data?.totalPages || 1}
              compact
              className="w-full xl:max-w-[520px]"
              controls={
                <SortSelect
                  className="h-7 w-[112px] text-[11px] sm:w-[132px] sm:text-xs"
                  options={[
                    { label: "Newest", sortBy: "CreatedAt", sortDirection: "desc" },
                    { label: "Oldest", sortBy: "CreatedAt", sortDirection: "asc" },
                    { label: "Status A-Z", sortBy: "Status", sortDirection: "asc" },
                    { label: "Status Z-A", sortBy: "Status", sortDirection: "desc" },
                  ]}
                  setPage={setPage}
                  setSort={setSort}
                  sort={sort}
                />
              }
            />
          ) : null}
        </div>
        <div className="flex items-center justify-start xl:justify-end xl:justify-self-end">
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
                <div className="hidden gap-2 lg:grid lg:grid-cols-4">
                  {Array.from({ length: 4 }).map((_, index) => (
                    <Skeleton key={index} className="h-64" />
                  ))}
                </div>
                <Skeleton className="h-[360px] lg:hidden" />
              </div>
            }
          >
            <div className="space-y-2.5 lg:hidden">
              <Field label="Lead stage">
                <SelectField
                  className="h-8 text-xs"
                  value={mobileLeadStage}
                  onValueChange={setMobileLeadStage}
                >
                  {grouped.map((column) => (
                    <option key={column.label} value={column.label}>
                      {column.label} ({column.items.length})
                    </option>
                  ))}
                </SelectField>
              </Field>
              <Card size="sm">
                <CardHeader className="px-3 pb-0">
                  <div className="flex items-center justify-between">
                    <CardTitle className="text-sm">{mobileLeadGroup.label}</CardTitle>
                    <StatusPill>{mobileLeadGroup.items.length}</StatusPill>
                  </div>
                </CardHeader>
                <CardContent className="space-y-2 px-2.5 py-2.5">
                  {mobileLeadGroup.items.length ? (
                    mobileLeadGroup.items.map((lead) => (
                      <Card
                        key={lead.id}
                        className="border-white/10 bg-[var(--panel-soft)] transition hover:border-white/16 hover:bg-[var(--panel-soft-strong)]"
                        size="sm"
                      >
                        <CardContent className="p-0">
                          <Button
                            variant="ghost"
                            className="h-auto w-full justify-start rounded-[inherit] p-3 text-left hover:bg-transparent"
                            onClick={() => openLead(lead)}
                            type="button"
                          >
                            <div className="flex w-full flex-col gap-2">
                              <div className="flex items-center justify-between gap-3">
                                <StatusBadge
                                  status={leadStatuses.find((item) => item.label === lead.status)?.value || lead.status}
                                />
                                <span className="text-[10px] text-[var(--muted-foreground)]">
                                  {formatDate(lead.createdAt)}
                                </span>
                              </div>
                              <div className="min-w-0">
                                <p className="truncate text-[13px] font-medium text-white">{lead.contactName}</p>
                                <p className="truncate text-[11px] text-[var(--muted-foreground)]">{lead.companyName}</p>
                              </div>
                              <p className="truncate text-[11px] text-[var(--muted-foreground)]">
                                {formatLeadContactLine(lead)}
                              </p>
                            </div>
                          </Button>
                        </CardContent>
                      </Card>
                    ))
                  ) : (
                    <p className="text-sm text-[var(--muted-foreground)]">
                      No {mobileLeadGroup.label.toLowerCase()} leads on this page.
                    </p>
                  )}
                </CardContent>
              </Card>
            </div>
            <div className="hidden gap-2 lg:grid lg:grid-cols-4">
              {grouped.map((column) => (
                <Card key={column.label} size="sm">
                  <CardHeader className="px-3 pb-0">
                    <div className="flex items-center justify-between">
                      <CardTitle className="text-sm sm:text-base">{column.label}</CardTitle>
                      <StatusPill>{column.items.length}</StatusPill>
                    </div>
                  </CardHeader>
                  <CardContent className="space-y-2 px-2.5 py-2.5">
                    {column.items.length ? (
                      column.items.map((lead) => (
                        <Card
                          key={lead.id}
                          className="border-white/10 bg-[var(--panel-soft)] transition hover:border-white/16 hover:bg-[var(--panel-soft-strong)]"
                          size="sm"
                        >
                          <CardContent className="p-0">
                            <Button
                              variant="ghost"
                              className="h-auto w-full justify-start rounded-[inherit] p-3 text-left hover:bg-transparent sm:p-4 lg:p-5"
                              onClick={() => openLead(lead)}
                              type="button"
                            >
                              <div className="flex w-full flex-col gap-2.5">
                                <div className="flex items-center justify-between gap-3">
                                  <StatusBadge
                                    status={leadStatuses.find((item) => item.label === lead.status)?.value || lead.status}
                                  />
                                  <span className="text-[10px] text-[var(--muted-foreground)] sm:text-xs">
                                    {formatDate(lead.createdAt)}
                                  </span>
                                </div>
                                <div className="min-w-0">
                                  <p className="truncate text-[13px] font-medium text-white sm:text-[15px]">{lead.contactName}</p>
                                  <p className="truncate text-[11px] text-[var(--muted-foreground)] sm:text-sm">{lead.companyName}</p>
                                </div>
                                <p className="truncate text-[11px] text-[var(--muted-foreground)] sm:text-sm">
                                  {formatLeadContactLine(lead)}
                                </p>
                              </div>
                            </Button>
                          </CardContent>
                        </Card>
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
          <Dialog
            open={Boolean(activeLeadDetail)}
            onOpenChange={(open) => {
              if (!open) {
                setConfirmLeadStatus(null);
                setActiveLead(null);
              }
            }}
          >
            <DialogContent className="max-h-[90vh] !w-[min(96vw,1180px)] overflow-y-auto sm:max-w-none">
              {activeLeadDetail ? (
                <>
                  <DialogHeader>
                    <DialogDescription>Lead detail</DialogDescription>
                    <div className="flex items-start justify-between gap-3">
                      <DialogTitle>{activeLeadDetail.contactName}</DialogTitle>
                      {currentRole === "Admin" ? (
                        <Button
                          className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                          size="sm"
                          type="button"
                          variant="ghost"
                          onClick={softDeleteLead}
                        >
                          <Trash2 className="mr-2 h-4 w-4" />
                          Delete
                        </Button>
                      ) : null}
                    </div>
                    <DialogDescription>
                      {activeLeadDetail.companyName} · {activeLeadDetail.contactEmail}
                    </DialogDescription>
                  </DialogHeader>
                  <div className="grid gap-4 lg:grid-cols-[0.9fr_1.1fr]">
                    <DetailSection
                      description="Lead status, follow-up actions, and order state"
                      title="Lead workflow"
                    >
                      <div className="flex flex-col gap-3">
                        {currentRole !== "SalesManager" ? (
                          <Field label={leadStatusLocked ? "Final status" : "Status control"}>
                            <SelectField
                              className={
                                leadStatusLocked
                                  ? "cursor-not-allowed border-white/5 bg-white/5 text-slate-400"
                                  : ""
                              }
                              disabled={leadStatusLocked}
                              value={String(
                                leadStatuses.find((item) => item.label === activeLeadDetail.status)?.value || 1
                              )}
                              onChange={(event) => requestLeadStatusChange(event.target.value)}
                            >
                              {allowedLeadStatuses.map((status) => (
                                <option key={status.value} value={status.value}>
                                  {status.label}
                                </option>
                              ))}
                            </SelectField>
                          </Field>
                        ) : null}

                        <div className="flex flex-wrap gap-2">
                          {currentRole !== "SalesManager" && ["Contacted", "Qualified"].includes(activeLeadDetail.status) ? (
                            <Button
                              variant="outline"
                              size="sm"
                              onClick={() => setModal({ type: "create-followup", leadId: activeLeadDetail.id })}
                            >
                              Schedule follow-up
                            </Button>
                          ) : null}
                          {activeLeadDetail.status === "Won" && !activeLeadDetail.order ? (
                            <Button
                              size="sm"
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
                          ) : null}
                        </div>

                        {!activeLeadDetail.order ? (
                          <Card className="border-dashed border-white/10 bg-[var(--panel-soft)]" size="sm">
                            <CardContent className="px-3 py-3 text-xs text-slate-400 sm:px-4 sm:py-4 sm:text-sm">
                              Orders are available only after the lead is marked as won.
                            </CardContent>
                          </Card>
                        ) : (
                          <DetailSection
                            action={
                              canMutateLeadOrderItems || currentRole === "Admin" ? (
                                <div className="flex items-center gap-2">
                                  {canMutateLeadOrderItems ? (
                                    <>
                                      <Tooltip>
                                        <TooltipTrigger asChild>
                                          <Button
                                            aria-label={activeLeadOrderLocked ? "Unlock order" : "Lock order"}
                                            size="icon-sm"
                                            type="button"
                                            variant={activeLeadOrderLocked ? "secondary" : "outline"}
                                            onClick={toggleLeadOrderLock}
                                          >
                                            {activeLeadOrderLocked ? (
                                              <Unlock className="h-4 w-4" />
                                            ) : (
                                              <Lock className="h-4 w-4" />
                                            )}
                                          </Button>
                                        </TooltipTrigger>
                                        <TooltipContent>
                                          {activeLeadOrderLocked ? "Unlock order" : "Lock order"}
                                        </TooltipContent>
                                      </Tooltip>
                                      <Button
                                        aria-label="Delete all order items"
                                        className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                        disabled={activeLeadOrderLocked || !activeLeadDetail.orderItems.length}
                                        size="icon-sm"
                                        type="button"
                                        variant="ghost"
                                        onClick={hardDeleteAllLeadOrderItems}
                                      >
                                        <Trash2 className="h-[18px] w-[18px]" />
                                      </Button>
                                      <Button
                                        aria-label="Add order item"
                                        disabled={activeLeadOrderLocked}
                                        variant="secondary"
                                        size="icon-sm"
                                        onClick={() =>
                                          setModal({
                                            type: "create-order-item",
                                            orderId: activeLeadDetail.order.id,
                                          })
                                        }
                                      >
                                        <Plus className="h-4 w-4" />
                                      </Button>
                                    </>
                                  ) : null}
                                  {currentRole === "Admin" ? (
                                    <Button
                                      aria-label="Delete order"
                                      className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                      size="icon-sm"
                                      type="button"
                                      variant="ghost"
                                      onClick={softDeleteLeadOrder}
                                    >
                                      <Trash2 className="h-[18px] w-[18px]" />
                                    </Button>
                                  ) : null}
                                </div>
                              ) : null
                            }
                            description="Won leads expose a linked order"
                            title={`Order #${activeLeadDetail.order.id}`}
                          >
                            <div className="space-y-4">
                              <div className="grid gap-2.5 sm:grid-cols-3">
                                <Metric label="Total" value={formatMoney(activeLeadDetail.order.totalAmount)} />
                                <Metric label="Items" value={activeLeadDetail.orderItems.length || 0} />
                                <Metric
                                  label="Status"
                                  value={
                                    activeLeadDetail.order.isLocked
                                      ? "Locked"
                                      : activeLeadDetail.orderItems.length
                                        ? "Active"
                                        : "Empty"
                                  }
                                />
                              </div>
                              {activeLeadDetail.order.isLocked ? (
                                <div className="flex items-center gap-2 rounded-lg border border-sky-300/20 bg-sky-400/10 px-3 py-2 text-xs font-medium text-sky-100">
                                  <Lock className="h-3.5 w-3.5" />
                                  Order items are visible but locked.
                                </div>
                              ) : null}
                              {!activeLeadDetail.orderItems.length ? (
                                <Alert className="border-amber-300/25 bg-amber-400/10 text-amber-50">
                                  <ShoppingCart className="h-4 w-4" />
                                  <AlertTitle>Empty order</AlertTitle>
                                  <AlertDescription>
                                    This won lead has an order with no line items, so revenue is currently 0.
                                  </AlertDescription>
                                </Alert>
                              ) : null}
                              <div className="space-y-2">
                                {activeLeadDetail.orderItems.length ? (
                                  activeLeadDetail.orderItems.map((item) => (
                                    <Card
                                      key={item.id}
                                      className="border-white/10 bg-[var(--panel-soft)]"
                                      size="sm"
                                    >
                                      <CardContent className="flex items-center justify-between gap-3 px-3 py-3">
                                        <div className="min-w-0 space-y-1">
                                          <p className="truncate text-sm font-medium text-white">
                                            {item.quantity} × {item.productName || `Product #${item.productId}`}
                                          </p>
                                          <p className="text-xs text-slate-400">
                                            {formatMoney(item.unitPrice)}
                                            {item.discountPercent ? ` · ${item.discountPercent}% discount` : ""}
                                          </p>
                                        </div>
                                        {canMutateLeadOrderItems ? (
                                          <Button
                                            aria-label="Delete order item"
                                            className="shrink-0 text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                            disabled={activeLeadDetail.order.isLocked}
                                            size="icon-sm"
                                            type="button"
                                            variant="ghost"
                                            onClick={() => hardDeleteLeadOrderItem(item)}
                                          >
                                            <Trash2 className="h-[18px] w-[18px]" />
                                          </Button>
                                        ) : null}
                                      </CardContent>
                                    </Card>
                                  ))
                                ) : (
                                  <p className="text-sm text-slate-400">No order items yet.</p>
                                )}
                              </div>
                            </div>
                          </DetailSection>
                        )}
                      </div>
                    </DetailSection>
                    <TableCard title="Follow-up timeline" description="Activity history and completion status">
                      {(activeLeadDetail.followups || []).length ? (
                        <div className="flex flex-col gap-2.5">
                          {activeLeadDetail.followups.map((followup) => (
                            <Card key={followup.id} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                              <CardContent className="space-y-2.5 px-3 py-3">
                                <div className="flex flex-col gap-2 md:flex-row md:items-start md:justify-between">
                                  <div className="min-w-0">
                                    <p className="text-sm font-medium text-white">{formatDateTime(followup.dueAt)}</p>
                                    <p className="text-xs text-slate-400">{followup.notes || "No notes"}</p>
                                    <p className="mt-1.5 text-[10px] text-slate-500">
                                      {followup.completedAt
                                        ? `Completed ${formatDateTime(followup.completedAt)}`
                                        : "Pending"}
                                    </p>
                                  </div>
                                  <div className="flex gap-2">
                                    {canMutateLeadFollowUp(followup) &&
                                    !followup.completedAt &&
                                    !["Won", "Lost"].includes(activeLeadDetail.status) ? (
                                      <Button
                                        variant="ghost"
                                        size="sm"
                                        onClick={() => setModal({ type: "edit-followup", followup })}
                                      >
                                        Edit
                                      </Button>
                                    ) : null}
                                    {canMutateLeadFollowUp(followup) &&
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
                                    {canShowDeleteFollowUp(followup) ? (
                                      <Button
                                        aria-label="Delete follow-up"
                                        className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                        size="icon-sm"
                                        type="button"
                                        variant="ghost"
                                        onClick={() => softDeleteLeadFollowUp(followup)}
                                      >
                                        <Trash2 className="h-[18px] w-[18px]" />
                                      </Button>
                                    ) : null}
                                  </div>
                                </div>
                              </CardContent>
                            </Card>
                          ))}
                        </div>
                      ) : (
                        <p className="text-sm text-slate-400">No follow-ups returned.</p>
                      )}
                    </TableCard>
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
        setWorkspace={setWorkspace}
        toast={toast}
        onRefresh={async () => {
          if (scope.valid) {
            const data = await api.getLeadsBySalesRep(scope.employeeId, {
          page,
          pageSize,
          search: deferredSearch.trim() || null,
          ...getSortParams(sort),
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
        setWorkspace={setWorkspace}
        toast={toast}
      />
      <ConfirmationDialog
        open={confirmDeleteAllOrderItems}
        onOpenChange={setConfirmDeleteAllOrderItems}
        title="Clear order items?"
        description={
          activeLeadDetail?.order
            ? `Delete all ${activeLeadDetail.orderItems.length} line item(s) from Order #${activeLeadDetail.order.id}? The order will remain visible as empty.`
            : "Delete all line items from this order?"
        }
        confirmLabel="Delete all items"
        onConfirm={confirmDeleteAllLeadOrderItems}
      />
      <ConfirmationDialog
        open={Boolean(confirmDeleteOrderItem)}
        onOpenChange={(open) => !open && setConfirmDeleteOrderItem(null)}
        title="Delete order item?"
        description={
          confirmDeleteOrderItem
            ? `Delete ${confirmDeleteOrderItem.productName || `Product #${confirmDeleteOrderItem.productId}`} from this order? The order total will be recalculated immediately.`
            : "Delete this order item?"
        }
        confirmLabel="Delete item"
        onConfirm={confirmDeleteLeadOrderItemAction}
      />
      <ConfirmationDialog
        open={confirmDeleteLeadOrder}
        onOpenChange={setConfirmDeleteLeadOrder}
        title="Delete order?"
        description={
          activeLeadDetail?.order
            ? `Delete Order #${activeLeadDetail.order.id}? It will be removed from operational order lists, while soft-deleted revenue history remains available for analytics. Restoring the order later does not rebuild operational references that may have been deleted separately.`
            : "Delete this order?"
        }
        confirmLabel="Delete order"
        onConfirm={confirmDeleteLeadOrderAction}
      />
      <ConfirmationDialog
        open={confirmDeleteLead}
        onOpenChange={setConfirmDeleteLead}
        title="Delete lead?"
        description={
          activeLeadDetail
            ? `Delete ${activeLeadDetail.contactName}'s lead? Related follow-ups and orders will be removed from operational views. Restoring this lead later does not automatically restore those operational references.`
            : "Delete this lead?"
        }
        confirmLabel="Delete lead"
        onConfirm={confirmDeleteLeadAction}
      />
      <ConfirmationDialog
        open={Boolean(confirmLeadStatus)}
        onOpenChange={(open) => {
          if (!open && !updatingLeadStatus) {
            setConfirmLeadStatus(null);
          }
        }}
        title="Change lead status?"
        description={
          confirmLeadStatus
            ? `Move this lead from ${confirmLeadStatus.currentLabel} to ${confirmLeadStatus.nextLabel}? Backend workflow rules only allow forward transitions, and this change cannot be undone from the UI.`
            : "Change this lead status? Backend workflow rules only allow forward transitions, and this change cannot be undone from the UI."
        }
        confirmLabel={
          updatingLeadStatus
            ? "Updating..."
            : confirmLeadStatus
              ? `Change to ${confirmLeadStatus.nextLabel}`
              : "Change status"
        }
        confirmDisabled={updatingLeadStatus}
        onConfirm={confirmLeadStatusChange}
      />
      <ConfirmationDialog
        open={Boolean(confirmDeleteFollowUp)}
        onOpenChange={(open) => !open && setConfirmDeleteFollowUp(null)}
        title="Delete follow-up?"
        description={
          confirmDeleteFollowUp
            ? `Delete the follow-up due ${formatDateTime(confirmDeleteFollowUp.dueAt)}? It will be removed from the lead timeline and follow-up lists.`
            : "Delete this follow-up?"
        }
        confirmLabel="Delete follow-up"
        onConfirm={confirmDeleteLeadFollowUpAction}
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
  setWorkspace,
  toast,
}) {
  const [saving, setSaving] = useState(false);
  const [complianceError, setComplianceError] = useState("");
  const [leadCompanyIndustry, setLeadCompanyIndustry] = useState("0");

  const leadInitialRepId =
    currentRole === "SalesRep"
      ? currentUser.employeeId
      : scopeEmployee?.role === "SalesRep"
        ? scopeEmployee.id
        : repChoices[0]?.id || "";

  useEffect(() => {
    if (modal?.type === "create-lead") {
      setLeadCompanyIndustry("0");
    }
  }, [modal?.type]);

  return (
    <>
      <Dialog open={modal?.type === "create-lead"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent className="max-h-[92dvh] w-[min(96vw,784px)] overflow-y-auto sm:max-w-none">
          <DialogHeader>
            <DialogTitle>Log lead</DialogTitle>
            <DialogDescription>
              Lead creation keeps contact reuse and immediate follow-up scheduling in the backend.
            </DialogDescription>
          </DialogHeader>
          <form
            className="mx-auto grid w-full max-w-[656px] gap-4 md:grid-cols-2"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              const companyIndustry = Number(formData.get("companyIndustry"));
              setSaving(true);
              setComplianceError("");
              try {
                await api.createLead({
                  companyCustomIndustryName:
                    companyIndustry === 4 ? formData.get("companyCustomIndustryName") : null,
                  companyIndustry,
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
                const message = error instanceof Error ? error.message : String(error);
                if (/no-call list/i.test(message)) {
                  setComplianceError(message);
                }
                if (message === softDeletedLeadTargetError) {
                  toast.show(
                    currentRole === "Admin"
                      ? `Failed to log lead. ${softDeletedLeadTargetError}`
                      : `Failed to log lead. ${softDeletedLeadTargetError}. Contact your administrator for more information`,
                    "danger"
                  );
                } else {
                  toast.show(message, "danger");
                }
              } finally {
                setSaving(false);
              }
            }}
          >
            {complianceError ? (
              <Alert className="border-red-400/25 bg-red-500/10 text-red-50 md:col-span-2">
                <PhoneOff className="h-4 w-4" />
                <AlertTitle>Lead blocked by no-call compliance</AlertTitle>
                <AlertDescription>
                  {complianceError}. The backend reused or resolved the persisted contact/company and rejected outreach because an active NCL restriction exists.
                </AlertDescription>
              </Alert>
            ) : null}
            <Field label="Contact name">
              <Input name="name" placeholder="e.g. Jordan Lee" required />
            </Field>
            <Field label="Email">
              <Input name="email" type="email" placeholder="jordan.lee@example.com" required />
            </Field>
            <Field label="Phone">
              <Input name="phone" placeholder="+1 555 123 4567" />
            </Field>
            <Field label="Company name">
              <Input name="companyName" placeholder="e.g. Acme Logistics" required />
            </Field>
            <Field label="Industry">
              <SelectField
                name="companyIndustry"
                value={leadCompanyIndustry}
                onChange={(event) => setLeadCompanyIndustry(event.target.value)}
              >
                {industries.map((industry) => (
                  <option key={industry.value} value={industry.value}>
                    {industry.label}
                  </option>
                ))}
              </SelectField>
            </Field>
            {Number(leadCompanyIndustry) === 4 ? (
              <Field label="Custom industry">
                <Input
                  name="companyCustomIndustryName"
                  placeholder="e.g. Biotechnology"
                  required
                />
              </Field>
            ) : null}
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
              <DatePickerField
                name="initialFollowUpDueAt"
                required
                mode="datetime"
                defaultValue={`${todayInputValue()}T10:00`}
              />
            </Field>
            <Field className="md:col-span-2" label="Initial follow-up notes">
              <Textarea name="initialFollowUpNotes" placeholder="Context for the first callback" />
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
        setWorkspace={setWorkspace}
        toast={toast}
      />
    </>
  );
}

function FollowupDialogs({
  activeLead,
  api,
  assignableEmployees,
  eligibleLeadPage = 1,
  eligibleLeadState = { data: { items: [], totalPages: 1 }, loading: false },
  eligibleLeads = [],
  modal,
  onRefresh,
  setEligibleLeadPage,
  setModal,
  setWorkspace,
  toast,
}) {
  const [saving, setSaving] = useState(false);
  const navigate = useNavigate();

  const followup = modal?.followup || null;
  const completionResult = Number(modal?.result ?? 0);
  const [leadPickerOpen, setLeadPickerOpen] = useState(false);
  const [selectedLeadId, setSelectedLeadId] = useState("");
  const selectedLead =
    eligibleLeads.find((lead) => String(lead.id) === String(selectedLeadId)) ||
    eligibleLeads[0] ||
    null;

  useEffect(() => {
    if (modal?.type !== "create-followup") {
      setLeadPickerOpen(false);
      setSelectedLeadId("");
      return;
    }

    if (!eligibleLeads.length) {
      setSelectedLeadId("");
      return;
    }

    setSelectedLeadId((current) =>
      eligibleLeads.some((lead) => String(lead.id) === String(current))
        ? current
        : String(eligibleLeads[0].id)
    );
  }, [eligibleLeads, modal?.type]);

  return (
    <>
      <Dialog open={modal?.type === "create-followup"} onOpenChange={(open) => !open && setModal(null)}>
        <DialogContent className="w-[min(96vw,736px)] sm:max-w-none">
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
                <div>
                  <input name="leadId" type="hidden" value={selectedLeadId} />
                  <Popover open={leadPickerOpen} onOpenChange={setLeadPickerOpen}>
                    <PopoverTrigger asChild>
                      <Button
                        className="h-9 w-full justify-between border-white/10 bg-[var(--field)] text-left font-normal text-white hover:bg-[var(--panel-soft-strong)]"
                        disabled={eligibleLeadState.loading}
                        type="button"
                        variant="outline"
                      >
                        <span className="min-w-0 truncate">
                          {selectedLead
                            ? `${selectedLead.contactName} · ${selectedLead.companyName}`
                            : eligibleLeadState.loading
                              ? "Loading leads..."
                              : "Select lead"}
                        </span>
                        <ChevronDown className="h-4 w-4 shrink-0 text-slate-400" />
                      </Button>
                    </PopoverTrigger>
                    <PopoverContent
                      align="start"
                      className="w-[min(92vw,520px)] overflow-hidden border-white/10 bg-[rgba(5,17,32,0.98)] p-1 text-white shadow-2xl"
                    >
                      <Command shouldFilter={false} className="bg-transparent text-white">
                        <CommandList
                          className="max-h-[280px] overflow-y-scroll overscroll-contain pr-1 [scrollbar-width:thin]"
                          onWheel={(event) => {
                            event.currentTarget.scrollTop += event.deltaY;
                            event.stopPropagation();
                          }}
                        >
                          <CommandGroup heading="Eligible leads" className="overflow-visible">
                            <DataShell loading={eligibleLeadState.loading} skeleton={<Skeleton className="mx-2 my-2 h-24" />}>
                              {eligibleLeadState.error ? (
                                <CommandEmpty className="text-[var(--danger)]">{eligibleLeadState.error}</CommandEmpty>
                              ) : eligibleLeads.length ? (
                                <>
                                  {eligibleLeads.map((lead) => (
                                    <CommandItem
                                      key={lead.id}
                                      value={`${lead.contactName} ${lead.companyName}`}
                                      data-checked={String(selectedLeadId) === String(lead.id)}
                                      className="items-start text-white data-selected:bg-[var(--panel-soft-strong)] data-selected:text-white"
                                      onSelect={() => {
                                        setSelectedLeadId(String(lead.id));
                                        setLeadPickerOpen(false);
                                      }}
                                    >
                                      <div className="min-w-0">
                                        <p className="truncate text-sm font-medium">{lead.contactName}</p>
                                        <p className="truncate text-xs text-[var(--muted-foreground)]">
                                          {lead.companyName}
                                        </p>
                                      </div>
                                    </CommandItem>
                                  ))}
                                </>
                              ) : (
                                <CommandEmpty>No eligible leads returned.</CommandEmpty>
                              )}
                              {(eligibleLeadState.data?.totalPages || 1) > 1 ? (
                                <div className="mt-1 border-t border-white/10 pt-1">
                                  <div className="px-2 py-1 text-[10px] uppercase tracking-[0.12em] text-slate-500">
                                    Page {eligibleLeadPage}/{eligibleLeadState.data?.totalPages || 1}
                                  </div>
                                  <div className="grid grid-cols-2 gap-1">
                                    <Button
                                      className="h-7 text-xs"
                                      disabled={eligibleLeadPage <= 1}
                                      type="button"
                                      variant="ghost"
                                      onClick={() => setEligibleLeadPage?.((current) => Math.max(1, current - 1))}
                                    >
                                      Previous
                                    </Button>
                                    <Button
                                      className="h-7 text-xs"
                                      disabled={eligibleLeadPage >= (eligibleLeadState.data?.totalPages || 1)}
                                      type="button"
                                      variant="ghost"
                                      onClick={() =>
                                        setEligibleLeadPage?.((current) =>
                                          Math.min(eligibleLeadState.data?.totalPages || 1, current + 1)
                                        )
                                      }
                                    >
                                      Next
                                    </Button>
                                  </div>
                                </div>
                              ) : null}
                            </DataShell>
                          </CommandGroup>
                        </CommandList>
                      </Command>
                    </PopoverContent>
                  </Popover>
                  {eligibleLeadState.error ? (
                    <p className="text-xs text-red-300">{eligibleLeadState.error}</p>
                  ) : null}
                </div>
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
              <DatePickerField name="dueAt" mode="datetime" defaultValue={`${todayInputValue()}T10:00`} required />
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
            <DialogDescription>
              Existing notes are preserved. New notes are appended by the backend.
            </DialogDescription>
          </DialogHeader>
          {followup ? (
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const form = event.currentTarget;
                const formData = new FormData(form);
                const nextNotes = String(formData.get("notes") || "").trim();
                const nextDueAtInput = String(formData.get("dueAt") || "");
                const nextDueAt = new Date(nextDueAtInput).toISOString();
                const currentDueAtInput = toDatetimeLocal(followup.dueAt);

                if (!nextNotes && nextDueAtInput === currentDueAtInput) {
                  toast.show("No follow-up changes to save.");
                  setModal(null);
                  return;
                }

                setSaving(true);
                try {
                  await api.updateFollowUp(followup.id, {
                    dueAt: nextDueAt,
                    notes: nextNotes || null,
                  });
                  toast.show("Follow-up updated.");
                  await onRefresh();
                  setModal(null);
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Due at">
                <DatePickerField
                  defaultValue={toDatetimeLocal(followup.dueAt)}
                  name="dueAt"
                  required
                  mode="datetime"
                />
              </Field>
              <Field label="Notes">
                <Textarea
                  className="min-h-28 resize-y text-slate-300"
                  value={followup.notes || "No notes yet."}
                  readOnly
                />
              </Field>
              <Field label="New notes">
                <Textarea name="notes" placeholder="Optional note to append" />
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
                  const completion = await api.completeFollowUp(followup.id, {
                    completedAt: new Date(formData.get("completedAt")).toISOString(),
                    newFollowUpDueAt: result === 0 && newDue ? new Date(newDue).toISOString() : null,
                    newFollowUpNotes: result === 0 ? formData.get("newFollowUpNotes") || null : null,
                    result,
                  });
                  setModal(null);
                  await onRefresh();
                  if (result === 1) {
                    const leadId = completion?.leadId || followup.leadId;
                    const orderId = completion?.orderId;
                    let toastId;
                    toastId = toast.show(
                      <div className="space-y-3">
                        <p className="text-sm font-medium text-white">
                          Follow-up completed. The lead was won and an order was created.
                        </p>
                        <div className="flex flex-wrap gap-2">
                          <Button
                            size="sm"
                            type="button"
                            variant="secondary"
                            onClick={() => {
                              setWorkspace((current) => ({
                                ...current,
                                pendingLeadDetailId: leadId,
                              }));
                              sonnerToast.dismiss(toastId);
                              navigate("/leads");
                            }}
                          >
                            See lead details
                          </Button>
                          {orderId ? (
                            <Button
                              size="sm"
                              type="button"
                              variant="secondary"
                              onClick={() => {
                                setWorkspace((current) => ({
                                  ...current,
                                  pendingOrderDetailId: orderId,
                                }));
                                sonnerToast.dismiss(toastId);
                                navigate(`/orders?orderId=${orderId}`);
                              }}
                            >
                              See order details
                            </Button>
                          ) : null}
                        </div>
                      </div>,
                      "neutral",
                      { duration: 12000 }
                    );
                  } else {
                    toast.show("Follow-up completed.");
                  }
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Completed at">
                <DatePickerField
                  defaultValue={toDatetimeLocal(new Date().toISOString())}
                  name="completedAt"
                  required
                  mode="datetime"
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
                    <DatePickerField name="newFollowUpDueAt" mode="datetime" defaultValue="" allowEmpty />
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
  const [queuePageSize, setQueuePageSize] = useState(operationalPageSize);
  const [queueView, setQueueView] = useState("today");
  const [queueRefreshTick, setQueueRefreshTick] = useState(0);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [modal, setModal] = useState(null);
  const [eligibleLeadState, setEligibleLeadState] = useState({
    data: { items: [], totalPages: 1 },
    error: "",
    loading: false,
  });
  const [eligibleLeadPage, setEligibleLeadPage] = useState(1);
  const [myTeam, setMyTeam] = useState([]);
  const [confirmDeleteFollowUp, setConfirmDeleteFollowUp] = useState(null);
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
    if (!scope.valid && currentRole !== "SalesRep") {
      setState({ data: null, error: "", loading: false });
      return;
    }

    let active = true;
    setState({ data: null, error: "", loading: true });

    const activePage = queueView === "today" ? todayPage : pendingPage;
    const request =
      queueView === "today"
        ? api.getFollowUpsToday({
            employeeId: scope.employeeId || currentUser.employeeId,
            page: activePage,
            pageSize: queuePageSize,
          })
        : api.getPendingFollowUps(scope.employeeId || currentUser.employeeId, {
            excludeDueToday: true,
            page: activePage,
            pageSize: queuePageSize,
          });

    request
      .then((data) => {
        if (!active) {
          return;
        }

        setState((current) => ({
          data: {
            ...(current.data || {}),
            [queueView]: data,
          },
          error: "",
          loading: false,
        }));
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
  }, [
    api,
    currentRole,
    currentUser.employeeId,
    pendingPage,
    queuePageSize,
    queueRefreshTick,
    queueView,
    scope.employeeId,
    scope.valid,
    todayPage,
  ]);

  const assignableEmployees = myTeam.length ? myTeam.filter((item) => item.role === "SalesRep") : [me].filter(Boolean);
  const activeQueue = queueView === "today" ? state.data?.today : state.data?.pending;
  const activeQueueItems = activeQueue?.items || [];
  const activeQueuePage = queueView === "today" ? todayPage : pendingPage;
  const setActiveQueuePage = queueView === "today" ? setTodayPage : setPendingPage;
  const showFollowUpActions = currentRole !== "SalesManager";
  const activeQueueMeta =
    queueView === "today"
      ? {
          description: "Calls and callbacks that should not be missed.",
          statusLabel: "Today",
          title: "Due today",
        }
      : {
          description: "Upcoming and overdue outreach for the current scope.",
          statusLabel: "Pending",
          title: "Pending queue",
        };
  const canShowDeleteFollowUp = (followup) =>
    currentRole === "Admin" ||
    (currentRole === "SalesRep" &&
      (Number(currentUser.employeeId) === Number(followup.assignedTo) ||
        Number(currentUser.employeeId) === Number(followup.leadOwnerId)));
  const canMutateFollowUp = (followup) =>
    currentRole === "Admin" ||
    (currentRole === "SalesRep" && Number(currentUser.employeeId) === Number(followup.assignedTo));

  async function openCreateFollowUp() {
    setEligibleLeadPage(1);
    setModal({ type: "create-followup", leadId: null });
  }

  useEffect(() => {
    if (modal?.type !== "create-followup" || !scope.valid) {
      return undefined;
    }

    let active = true;
    setEligibleLeadState((current) => ({ ...current, error: "", loading: true }));

    api
      .getLeadsBySalesRep(scope.employeeId || currentUser.employeeId, {
        page: eligibleLeadPage,
        pageSize: operationalPageSize,
      })
      .then((data) => {
        if (!active) {
          return;
        }

        setEligibleLeadState({
          data: {
            ...data,
            items: (data.items || []).filter(
              (item) => item.status === "Contacted" || item.status === "Qualified"
            ),
          },
          error: "",
          loading: false,
        });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setEligibleLeadState({
          data: { items: [], totalPages: 1 },
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [
    api,
    currentUser.employeeId,
    eligibleLeadPage,
    modal?.type,
    scope.employeeId,
    scope.valid,
  ]);

  function softDeleteFollowUp(followup) {
    setConfirmDeleteFollowUp(followup);
  }

  async function confirmDeleteFollowUpAction() {
    if (!confirmDeleteFollowUp) {
      setConfirmDeleteFollowUp(null);
      return;
    }

    try {
      await api.softDeleteFollowUp(confirmDeleteFollowUp.id);
      toast.show("Follow-up deleted.");
      setConfirmDeleteFollowUp(null);
      setQueueRefreshTick((current) => current + 1);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  return (
    <Page
      title="Follow-up command center"
      description={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
      action={
        <div className="flex flex-col gap-2 md:flex-row md:items-end">
          <FocusToolbar
            api={api}
            currentRole={currentRole}
            focusEmployee={focusEmployee}
            setWorkspace={setWorkspace}
          />
          {currentRole === "SalesRep" ? (
            <Button className="h-8 px-3 text-[11px] sm:h-9 sm:px-4" onClick={openCreateFollowUp}>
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
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Queue", description: "Switch today and pending", icon: CalendarDays },
              { label: "Outreach", description: "Edit or complete follow-ups", icon: ClipboardList },
              { label: "Ownership", description: "Scoped to focused employee", icon: Users },
            ]}
          />
          <TableCard
            title={activeQueueMeta.title}
            description={activeQueueMeta.description}
            className="w-full max-w-[1280px] border-white/8 shadow-none"
            action={
              <div className="flex w-full flex-col gap-2 sm:w-auto sm:flex-row sm:items-center">
                <SelectField
                  className="h-8 w-full text-xs sm:w-[220px]"
                  value={queueView}
                  onChange={(event) => setQueueView(event.target.value)}
                >
                  <option value="today">Due today</option>
                  <option value="pending">Pending queue</option>
                </SelectField>
              </div>
            }
          >
          <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <div className="space-y-2 sm:hidden">
              {activeQueueItems.map((item) => (
                <Card key={item.id} size="sm">
                  <CardContent className="space-y-1.5 px-2.5 py-2.5">
                    <div className="flex items-start justify-between gap-1.5">
                      <div className="min-w-0">
                        <p className="truncate text-xs font-medium text-white">{item.contactName}</p>
                        <p className="truncate text-[10px] text-slate-400">{item.companyName}</p>
                      </div>
                      <StatusPill tone={item.isOverdue ? "danger" : "accent"}>
                        {item.isOverdue ? "Overdue" : activeQueueMeta.statusLabel}
                      </StatusPill>
                    </div>
                    <p className="truncate text-[10px] text-slate-400">{item.leadOwnerName}</p>
                    <p className="text-[10px] text-slate-400">{formatDateTime(item.dueAt)}</p>
                    {showFollowUpActions ? (
                      <div className="flex justify-end">
                        <RowActionMenu
                          items={[
                            canMutateFollowUp(item)
                              ? {
                                  label: "Edit",
                                  onSelect: () => setModal({ type: "edit-followup", followup: item }),
                                }
                              : null,
                            canMutateFollowUp(item) && !item.completedAt
                              ? {
                                  label: "Complete",
                                  onSelect: () => setModal({ type: "complete-followup", followup: item }),
                                }
                              : null,
                            canShowDeleteFollowUp(item)
                              ? {
                                  label: "Delete",
                                  destructive: true,
                                  icon: <Trash2 className="h-4 w-4 text-red-400" />,
                                  onSelect: () => softDeleteFollowUp(item),
                                }
                              : null,
                          ]}
                        />
                      </div>
                    ) : null}
                  </CardContent>
                </Card>
              ))}
            </div>
            <div className="hidden sm:block">
              <RowTable
                columns={[
                  "Contact",
                  "Company",
                  "Lead owner",
                  "Due",
                  "Status",
                  ...(showFollowUpActions ? ["Actions"] : []),
                ]}
                rows={activeQueueItems.map((item) => (
                  <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                    <TableCell className="max-w-[180px] truncate px-3 py-3 text-white">{item.contactName}</TableCell>
                    <TableCell className="max-w-[180px] truncate px-3 py-3 text-slate-400">{item.companyName}</TableCell>
                    <TableCell className="max-w-[180px] truncate px-3 py-3 text-slate-400">{item.leadOwnerName}</TableCell>
                    <TableCell className="whitespace-nowrap px-3 py-3 text-slate-400">{formatDateTime(item.dueAt)}</TableCell>
                    <TableCell className="px-3 py-3">
                      <StatusPill tone={item.isOverdue ? "danger" : "accent"}>
                        {item.isOverdue ? "Overdue" : activeQueueMeta.statusLabel}
                      </StatusPill>
                    </TableCell>
                    {showFollowUpActions ? (
                      <TableCell className="px-3 py-3">
                        <RowActionMenu
                          items={[
                            canMutateFollowUp(item)
                              ? {
                                  label: "Edit",
                                  onSelect: () => setModal({ type: "edit-followup", followup: item }),
                                }
                              : null,
                            canMutateFollowUp(item) && !item.completedAt
                              ? {
                                  label: "Complete",
                                  onSelect: () => setModal({ type: "complete-followup", followup: item }),
                                }
                              : null,
                            canShowDeleteFollowUp(item)
                              ? {
                                  label: "Delete",
                                  destructive: true,
                                  icon: <Trash2 className="h-4 w-4 text-red-400" />,
                                  onSelect: () => softDeleteFollowUp(item),
                                }
                              : null,
                          ]}
                        />
                      </TableCell>
                    ) : null}
                  </TableRow>
                ))}
              />
            </div>
            <Pager
              page={activeQueuePage}
              pageSize={queuePageSize}
              setPage={setActiveQueuePage}
              setPageSize={(nextPageSize) => {
                setQueuePageSize(nextPageSize);
                setPendingPage(1);
                setTodayPage(1);
              }}
              totalPages={activeQueue?.totalPages || 1}
            />
          </DataShell>
          </TableCard>
        </div>
      )}
      <FollowupDialogs
        api={api}
        assignableEmployees={assignableEmployees}
        eligibleLeadPage={eligibleLeadPage}
        eligibleLeadState={eligibleLeadState}
        eligibleLeads={eligibleLeadState.data.items || []}
        modal={modal}
        onRefresh={async () => {
          const activePage = queueView === "today" ? todayPage : pendingPage;
          const data =
            queueView === "today"
              ? await api.getFollowUpsToday({
                  employeeId: scope.employeeId || currentUser.employeeId,
                  page: activePage,
                  pageSize: queuePageSize,
                })
              : await api.getPendingFollowUps(scope.employeeId || currentUser.employeeId, {
                  excludeDueToday: true,
                  page: activePage,
                  pageSize: queuePageSize,
                });

          setState((current) => ({
            data: {
              ...(current.data || {}),
              [queueView]: data,
            },
            error: "",
            loading: false,
          }));
        }}
        setEligibleLeadPage={setEligibleLeadPage}
        setModal={setModal}
        setWorkspace={setWorkspace}
        toast={toast}
      />
      <ConfirmationDialog
        open={Boolean(confirmDeleteFollowUp)}
        onOpenChange={(open) => !open && setConfirmDeleteFollowUp(null)}
        title="Delete follow-up?"
        description={
          confirmDeleteFollowUp
            ? `Delete the follow-up due ${formatDateTime(confirmDeleteFollowUp.dueAt)}? It will be removed from the lead timeline and follow-up lists.`
            : "Delete this follow-up?"
        }
        confirmLabel="Delete follow-up"
        onConfirm={confirmDeleteFollowUpAction}
      />
    </Page>
  );
}

function OrdersPage({ api, currentRole, currentUser, me, focusEmployee, setWorkspace, toast, workspace }) {
  const location = useLocation();
  const navigate = useNavigate();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [sort, setSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [activeOrder, setActiveOrder] = useState(null);
  const [modal, setModal] = useState(null);
  const [confirmDeleteAllOrderItems, setConfirmDeleteAllOrderItems] = useState(false);
  const [confirmDeleteOrderItem, setConfirmDeleteOrderItem] = useState(null);
  const [confirmDeleteOrder, setConfirmDeleteOrder] = useState(null);
  const suppressOrderDialogCloseRef = useRef(false);
  const orderChildDialogOpen =
    Boolean(confirmDeleteOrderItem) ||
    confirmDeleteAllOrderItems ||
    Boolean(confirmDeleteOrder) ||
    modal?.type === "create-order-item";

  function buildOrdersQuery(targetPage = page) {
    const baseQuery = {
      page: targetPage,
      pageSize,
      search: deferredQuery.trim() || null,
      ...getSortParams(sort),
    };

    return focusEmployee?.role === "SalesRep"
      ? { ...baseQuery, salesRepId: focusEmployee.id }
      : focusEmployee?.role === "SalesManager"
        ? { ...baseQuery, managerId: focusEmployee.id }
        : baseQuery;
  }

  function loadOrders(targetPage = page) {
    return api.getOrders(buildOrdersQuery(targetPage));
  }

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    loadOrders(page)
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
  }, [api, deferredQuery, focusEmployee, page, pageSize, sort]);

  async function openOrder(order) {
    try {
      const [detail, items] = await Promise.all([
        api.getOrderById(order.id),
        api.getOrderItemsByOrder(order.id),
      ]);
      setActiveOrder({ detail, items, summary: { ...order, ...detail } });
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  useEffect(() => {
    if (orderChildDialogOpen) {
      suppressOrderDialogCloseRef.current = true;
      return undefined;
    }

    if (!suppressOrderDialogCloseRef.current) {
      return undefined;
    }

    const timeoutId = window.setTimeout(() => {
      suppressOrderDialogCloseRef.current = false;
    }, 0);

    return () => window.clearTimeout(timeoutId);
  }, [orderChildDialogOpen]);

  async function refreshActiveOrder(orderId) {
    const [detail, items] = await Promise.all([
      api.getOrderById(orderId),
      api.getOrderItemsByOrder(orderId),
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
  }

  function hardDeleteOrderItem(item) {
    if (activeOrder?.summary?.isLocked) {
      toast.show("Order is locked. Unlock it before changing line items.", "danger");
      return;
    }

    if (!canMutateActiveOrderItems) {
      toast.show("Only the order owner or an admin can change order line items.", "danger");
      return;
    }

    setConfirmDeleteOrderItem(item);
  }

  async function confirmDeleteOrderItemAction() {
    if (!confirmDeleteOrderItem) {
      setConfirmDeleteOrderItem(null);
      return;
    }

    try {
      await api.hardDeleteOrderItem(confirmDeleteOrderItem.id);
      await refreshActiveOrder(confirmDeleteOrderItem.orderId || activeOrder.summary.id);
      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
      setConfirmDeleteOrderItem(null);
      toast.show("Order item deleted.");
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function hardDeleteAllOrderItems() {
    if (!activeOrder) {
      return;
    }

    if (activeOrder.summary.isLocked) {
      toast.show("Order is locked. Unlock it before changing line items.", "danger");
      return;
    }

    if (!canMutateActiveOrderItems) {
      toast.show("Only the order owner or an admin can change order line items.", "danger");
      return;
    }

    if (!activeOrder.items.length) {
      return;
    }

    setConfirmDeleteAllOrderItems(true);
  }

  async function confirmDeleteAllOrderItemsAction() {
    if (!activeOrder || !activeOrder.items.length) {
      setConfirmDeleteAllOrderItems(false);
      return;
    }

    try {
      await api.hardDeleteOrderItemsByOrder(activeOrder.summary.id);
      await refreshActiveOrder(activeOrder.summary.id);
      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
      setConfirmDeleteAllOrderItems(false);
      toast.show("All order items deleted.");
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  async function toggleOrderLock() {
    if (!activeOrder) {
      return;
    }

    const canToggle =
      currentRole === "Admin" ||
      Number(activeOrder.summary.salesRepId) === Number(currentUser?.employeeId);

    if (!canToggle) {
      toast.show("Only the order owner or an admin can lock or unlock this order.", "danger");
      return;
    }

    const nextLocked = !activeOrder.summary.isLocked;
    try {
      await api.updateOrderLock(activeOrder.summary.id, nextLocked);
      await refreshActiveOrder(activeOrder.summary.id);
      toast.show(nextLocked ? "Order locked." : "Order unlocked.");
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  function softDeleteOrder(order) {
    if (!order) {
      return;
    }

    if (currentRole !== "Admin") {
      toast.show("Only admins can delete orders.", "danger");
      return;
    }

    setConfirmDeleteOrder(order);
  }

  async function confirmDeleteOrderAction() {
    if (!confirmDeleteOrder) {
      return;
    }

    try {
      await api.softDeleteOrder(confirmDeleteOrder.id);
      toast.show("Order deleted.");
      setConfirmDeleteOrder(null);
      setActiveOrder((current) =>
        Number(current?.summary?.id) === Number(confirmDeleteOrder.id) ? null : current
      );

      const refreshed = await loadOrders(page);
      if (!(refreshed.items || []).length && page > 1) {
        setPage(page - 1);
      } else {
        setState({ data: refreshed, error: "", loading: false });
      }

      setWorkspace((current) => ({
        ...current,
        dataRefreshTick: (current.dataRefreshTick || 0) + 1,
      }));
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  useEffect(() => {
    const routeOrderId = new URLSearchParams(location.search).get("orderId");
    const pendingOrderId = routeOrderId || workspace?.pendingOrderDetailId;
    if (!pendingOrderId) {
      return;
    }

    openOrder({ id: pendingOrderId }).finally(() => {
      setWorkspace((current) =>
        Number(current.pendingOrderDetailId) === Number(pendingOrderId)
          ? { ...current, pendingOrderDetailId: null }
          : current
      );
      if (routeOrderId) {
        navigate("/orders", { replace: true });
      }
    });
  }, [location.search, workspace?.pendingOrderDetailId]);

  const activeOrderLocked = Boolean(activeOrder?.summary?.isLocked);
  const canToggleActiveOrderLock =
    Boolean(activeOrder) &&
    (currentRole === "Admin" ||
      Number(activeOrder?.summary?.salesRepId) === Number(currentUser?.employeeId));
  const canMutateActiveOrderItems = canToggleActiveOrderLock;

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
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Order book", description: "Review revenue and order totals", icon: ShoppingCart },
              { label: "Line items", description: "Open details to manage items", icon: Plus },
              { label: "Scoped revenue", description: "Filtered by focused employee", icon: BarChart3 },
            ]}
          />
          <TableCard title="Order book" className="w-full max-w-[1280px] border-white/8 shadow-none">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
              <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[280px]">
                <InputGroupAddon>
                  <Search className="h-3.5 w-3.5" />
                </InputGroupAddon>
                <InputGroupInput
                  className="h-8 text-xs text-white placeholder:text-slate-500"
                  placeholder="Search orders or number"
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                />
              </InputGroup>
            </div>
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <div className="grid grid-cols-2 gap-2 sm:hidden">
                {(state.data?.items || []).map((order) => (
                  <Card
                    key={order.id}
                    size="sm"
                    className={cn(Number(order.totalAmount || 0) === 0 && "border-amber-300/25 bg-amber-400/8")}
                  >
                    <CardContent className="space-y-1.5 px-2.5 py-2.5">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="text-xs font-medium text-white">Order #{order.id}</p>
                          <p className="truncate text-[10px] text-slate-400">{order.leadName}</p>
                        </div>
                        <div className="flex shrink-0 flex-col items-end gap-1">
                          <p className="text-xs text-white">{formatMoneyFixed(order.totalAmount)}</p>
                          {Number(order.totalAmount || 0) === 0 ? <StatusPill tone="warning">Empty</StatusPill> : null}
                        </div>
                      </div>
                      <p className="truncate text-[10px] text-slate-400">{order.salesRepName}</p>
                      <p className="text-[10px] text-slate-400">{formatDate(order.createdAt)}</p>
                      <div className="flex justify-end">
                        <RowActionMenu
                          items={[
                            { label: "Details", onSelect: () => openOrder(order) },
                            currentRole === "Admin"
                              ? { label: "Delete", destructive: true, onSelect: () => softDeleteOrder(order) }
                              : null,
                          ]}
                        />
                      </div>
                    </CardContent>
                  </Card>
                ))}
              </div>
              <div className="hidden sm:block">
                <RowTable
                  columns={[
                    sortableColumn("Order", "OrderId", sort, setSort, setPage, "desc"),
                    "Lead",
                    "Sales rep",
                    sortableColumn("Total", "TotalAmount", sort, setSort, setPage, "desc"),
                    sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                    "Actions",
                  ]}
                  rows={(state.data?.items || []).map((order) => (
                    <TableRow
                      key={order.id}
                      className={cn(
                        "border-white/10 hover:bg-[var(--panel-soft-strong)]",
                        Number(order.totalAmount || 0) === 0 && "bg-amber-400/6"
                      )}
                    >
                      <TableCell className="px-3 py-3 font-medium text-white">#{order.id}</TableCell>
                      <TableCell className="px-3 py-3">
                        <div className="space-y-0.5">
                          <p className="font-medium text-white">{order.leadName}</p>
                          <p className="text-sm text-slate-400">{order.leadEmail}</p>
                        </div>
                      </TableCell>
                      <TableCell className="px-3 py-3 text-slate-400">{order.salesRepName}</TableCell>
                      <TableCell className="px-3 py-3 text-white">
                        <div className="flex items-center gap-2">
                          {formatMoneyFixed(order.totalAmount)}
                          {Number(order.totalAmount || 0) === 0 ? <StatusPill tone="warning">Empty</StatusPill> : null}
                        </div>
                      </TableCell>
                      <TableCell className="px-3 py-3 text-slate-400">{formatDate(order.createdAt)}</TableCell>
                      <TableCell className="px-3 py-3">
                        <RowActionMenu
                          items={[
                            { label: "Details", onSelect: () => openOrder(order) },
                            currentRole === "Admin"
                              ? { label: "Delete", destructive: true, onSelect: () => softDeleteOrder(order) }
                              : null,
                          ]}
                        />
                      </TableCell>
                    </TableRow>
                  ))}
                />
              </div>
              <Pager
                page={page}
                pageSize={pageSize}
                setPage={setPage}
                setPageSize={setPageSize}
                totalPages={state.data?.totalPages || 1}
              />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog
        open={Boolean(activeOrder)}
        onOpenChange={(open) => {
          if (!open && !orderChildDialogOpen && !suppressOrderDialogCloseRef.current) {
            setActiveOrder(null);
          }
        }}
      >
        <DialogContent className="max-h-[90vh] !w-[min(96vw,1200px)] overflow-y-auto sm:max-w-none">
          {activeOrder ? (
            <>
              <DialogHeader>
                <DialogDescription>Order detail</DialogDescription>
                <div className="flex items-start justify-between gap-3">
                  <DialogTitle>Order #{activeOrder.summary.id}</DialogTitle>
                  {currentRole === "Admin" ? (
                    <Button
                      className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                      size="sm"
                      type="button"
                      variant="ghost"
                      onClick={() => softDeleteOrder(activeOrder.summary)}
                    >
                      <Trash2 className="mr-2 h-4 w-4" />
                      Delete
                    </Button>
                  ) : null}
                </div>
                <DialogDescription>
                  {activeOrder.summary.leadName} · {activeOrder.summary.salesRepName}
                </DialogDescription>
              </DialogHeader>
              <div className="grid gap-5 lg:grid-cols-[0.8fr_1.2fr]">
                <DetailSection description="Key order metadata" title="Order summary">
                  <div className="grid gap-3 sm:grid-cols-3 lg:grid-cols-1">
                    <Metric compact label="Total" value={formatMoney(activeOrder.summary.totalAmount)} />
                    <Metric compact label="Created" value={formatDateTime(activeOrder.summary.createdAt)} />
                    <Metric compact label="Lead email" value={activeOrder.summary.leadEmail} />
                  </div>
                </DetailSection>
                <TableCard
                  title="Order items"
                  description={
                    activeOrderLocked
                      ? "LOCKED: line item addition and deletion are disabled."
                      : "Add, remove, or clear order line items."
                  }
                  action={
                    canMutateActiveOrderItems ? (
                      <div className="flex items-center gap-2">
                        <Tooltip>
                          <TooltipTrigger asChild>
                            <Button
                              aria-label={activeOrderLocked ? "Unlock order" : "Lock order"}
                              size="icon-sm"
                              type="button"
                              variant={activeOrderLocked ? "secondary" : "outline"}
                              onClick={toggleOrderLock}
                            >
                              {activeOrderLocked ? <Unlock className="h-4 w-4" /> : <Lock className="h-4 w-4" />}
                            </Button>
                          </TooltipTrigger>
                          <TooltipContent>
                            {activeOrderLocked ? "Unlock order" : "Lock order"}
                          </TooltipContent>
                        </Tooltip>
                        <Button
                          aria-label="Delete all order items"
                          className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                          disabled={activeOrderLocked || !activeOrder.items.length}
                          size="icon-sm"
                          type="button"
                          variant="ghost"
                          onClick={hardDeleteAllOrderItems}
                        >
                          <Trash2 className="h-[18px] w-[18px]" />
                        </Button>
                        <Button
                          aria-label="Add order item"
                          disabled={activeOrderLocked}
                          size="icon-sm"
                          onClick={() => setModal({ type: "create-order-item", orderId: activeOrder.summary.id })}
                        >
                          <Plus className="h-4 w-4" />
                        </Button>
                      </div>
                    ) : null
                  }
                >
                  {activeOrderLocked ? (
                    <div className="flex items-center gap-2 rounded-lg border border-sky-300/20 bg-sky-400/10 px-3 py-2 text-xs font-medium text-sky-100">
                      <Lock className="h-3.5 w-3.5" />
                      This order is locked. Line items remain visible, but mutations are disabled.
                    </div>
                  ) : null}
                  {!activeOrder.items.length ? (
                    <Alert className="border-amber-300/25 bg-amber-400/10 text-amber-50">
                      <ShoppingCart className="h-4 w-4" />
                      <AlertTitle>Empty order</AlertTitle>
                      <AlertDescription>
                        This order has no line items, so its total is 0. Add an item or leave it clearly marked for cleanup.
                      </AlertDescription>
                    </Alert>
                  ) : null}
                  {activeOrder.items.length ? (
                    <div className="space-y-3">
                      {activeOrder.items.map((item) => (
                        <Card key={item.id} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                          <CardContent className="flex items-center justify-between gap-3 px-3 py-3">
                            <div className="min-w-0 space-y-1.5">
                              <p className="truncate text-sm font-medium text-white sm:text-base">
                                {item.quantity} × {item.productName || `Product #${item.productId}`}
                              </p>
                              <p className="text-xs text-[var(--muted-foreground)] sm:text-sm">
                                {formatMoney(item.unitPrice)} each
                                {item.discountPercent ? ` · ${item.discountPercent}% discount` : ""}
                              </p>
                            </div>
                            {canMutateActiveOrderItems ? (
                              <Button
                                aria-label="Delete order item"
                                className="shrink-0 text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                disabled={activeOrderLocked}
                                size="icon-sm"
                                type="button"
                                variant="ghost"
                                onClick={() => hardDeleteOrderItem(item)}
                              >
                                <Trash2 className="h-[18px] w-[18px]" />
                              </Button>
                            ) : null}
                          </CardContent>
                        </Card>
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
      <ConfirmationDialog
        open={confirmDeleteAllOrderItems}
        onOpenChange={setConfirmDeleteAllOrderItems}
        title="Clear order items?"
        description={
          activeOrder
            ? `Delete all ${activeOrder.items.length} line item(s) from Order #${activeOrder.summary.id}? The order stays visible and will be marked empty.`
            : "Delete all line items from this order?"
        }
        confirmLabel="Delete all items"
        onConfirm={confirmDeleteAllOrderItemsAction}
      />
      <ConfirmationDialog
        open={Boolean(confirmDeleteOrderItem)}
        onOpenChange={(open) => !open && setConfirmDeleteOrderItem(null)}
        title="Delete order item?"
        description={
          confirmDeleteOrderItem
            ? `Delete ${confirmDeleteOrderItem.productName || `Product #${confirmDeleteOrderItem.productId}`} from this order? The order total will be recalculated immediately.`
            : "Delete this order item?"
        }
        confirmLabel="Delete item"
        onConfirm={confirmDeleteOrderItemAction}
      />
      <ConfirmationDialog
        open={Boolean(confirmDeleteOrder)}
        onOpenChange={(open) => !open && setConfirmDeleteOrder(null)}
        title="Delete order?"
        description={
          confirmDeleteOrder
            ? `Delete Order #${confirmDeleteOrder.id}? It will be removed from operational order lists, while soft-deleted revenue history remains available for analytics. Restoring the order later does not rebuild operational references that may have been deleted separately.`
            : "Delete this order?"
        }
        confirmLabel="Delete order"
        onConfirm={confirmDeleteOrderAction}
      />
    </Page>
  );
}

function OrderItemDialog({ api, modal, onRefresh, setModal, toast }) {
  const [products, setProducts] = useState([]);
  const [businessPolicy, setBusinessPolicy] = useState(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (modal?.type !== "create-order-item") {
      return;
    }

    loadAllPagedItems(api.getProducts)
      .then((items) => setProducts(items || []))
      .catch(() => setProducts([]));

    api
      .getBusinessPolicy()
      .then((policy) => setBusinessPolicy(policy))
      .catch(() => setBusinessPolicy(null));
  }, [api, modal]);

  const formatDiscountRuleLabel = (rule) => {
    if (rule.minQuantity === 1 && rule.maxQuantity === 1) {
      return "1 ITEM";
    }

    if (rule.minQuantity === 2 && rule.maxQuantity === 2) {
      return "2 ITEMS";
    }

    if (rule.minQuantity === 3 && !rule.maxQuantity) {
      return "3+ ITEMS";
    }

    return String(rule.label || "").toUpperCase();
  };

  return (
    <Dialog open={modal?.type === "create-order-item"} onOpenChange={(open) => !open && setModal(null)}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Add order item</DialogTitle>
          <DialogDescription>
            Discount limits are enforced by backend policy and shown here for review.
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
          {businessPolicy?.discountRules?.length ? (
            <div className="grid grid-cols-3 gap-2 rounded-xl border border-white/10 bg-[var(--panel-soft)] p-2">
              {businessPolicy.discountRules.map((rule) => (
                <div key={rule.label} className="min-w-0 rounded-lg border border-white/8 bg-white/[0.03] p-2">
                  <p className="truncate text-[10px] uppercase tracking-[0.12em] text-slate-500">
                    {formatDiscountRuleLabel(rule)}
                  </p>
                  <p className="mt-1 text-sm font-semibold text-white">
                    {rule.maxDiscountPercent}% max
                  </p>
                </div>
              ))}
            </div>
          ) : (
            <Alert className="border-white/10 bg-[var(--panel-soft)] text-slate-200">
              <AlertTitle className="text-white">Backend discount policy active</AlertTitle>
              <AlertDescription className="text-slate-400">
                Policy values could not be loaded, but the backend still validates the final discount.
              </AlertDescription>
            </Alert>
          )}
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
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [sort, setSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [modal, setModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [editingProduct, setEditingProduct] = useState(null);
  const [descriptionProduct, setDescriptionProduct] = useState(null);
  const [deletingProduct, setDeletingProduct] = useState(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true, error: "" }));

    api
      .getProducts({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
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

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, deferredQuery, page, pageSize, sort]);

  async function refreshProducts() {
    const data = await api.getProducts({
      page,
      pageSize,
      search: deferredQuery.trim() || null,
      ...getSortParams(sort),
    });
    setState({ data, error: "", loading: false });
  }

  async function confirmDeleteProduct() {
    if (!deletingProduct || deleting) {
      return;
    }

    setDeleting(true);
    try {
      await api.softDeleteProduct(deletingProduct.id);
      setDeletingProduct(null);
      toast.show("Product deleted.");
      await refreshProducts();
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDeleting(false);
    }
  }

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
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Catalog", description: "Maintain product SKUs", icon: BriefcaseBusiness },
              { label: "Pricing", description: "Used on order line items", icon: BarChart3 },
              { label: "Descriptions", description: "Open full copy on demand", icon: ClipboardList },
            ]}
          />
          <TableCard title="Catalog" className="w-full max-w-[1280px] border-white/8 shadow-none">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
              <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[260px]">
                <InputGroupAddon>
                  <Search className="h-3.5 w-3.5" />
                </InputGroupAddon>
                <InputGroupInput
                  className="h-8 text-xs text-white placeholder:text-slate-500"
                  placeholder="Search products"
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                />
              </InputGroup>
            </div>
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <div className="grid grid-cols-2 gap-2 sm:hidden">
                {(state.data?.items || []).map((product) => (
                  <Card key={product.id} size="sm">
                    <CardContent className="space-y-1.5 px-2.5 py-2.5">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="truncate text-xs font-medium text-white">{product.name}</p>
                          <p className="line-clamp-2 text-[10px] text-slate-400">{product.description || "—"}</p>
                        </div>
                        <p className="shrink-0 text-xs text-white">{formatMoney(product.price)}</p>
                      </div>
                      <p className="text-[10px] text-slate-400">{formatDate(product.createdAt)}</p>
                      {currentRole === "Admin" ? (
                        <div className="flex justify-end">
                          <RowActionMenu
                            items={[
                              shouldShowDescriptionDisclosure(product.description)
                                ? { label: "See description", onSelect: () => setDescriptionProduct(product) }
                                : null,
                              { label: "Edit", onSelect: () => setEditingProduct(product) },
                              { label: "Delete", destructive: true, onSelect: () => setDeletingProduct(product) },
                            ]}
                          />
                        </div>
                      ) : shouldShowDescriptionDisclosure(product.description) ? (
                        <div className="flex justify-end">
                          <Button
                            className="h-7 px-2 text-[10px]"
                            size="sm"
                            variant="ghost"
                            onClick={() => setDescriptionProduct(product)}
                          >
                            See more
                          </Button>
                        </div>
                      ) : null}
                    </CardContent>
                  </Card>
                ))}
              </div>
              <div className="hidden sm:block">
                <RowTable
                  columns={
                    currentRole === "Admin"
                      ? [
                          sortableColumn("Product", "Name", sort, setSort, setPage),
                          "Description",
                          sortableColumn("Price", "Price", sort, setSort, setPage),
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                          "Actions",
                        ]
                      : [
                          sortableColumn("Product", "Name", sort, setSort, setPage),
                          "Description",
                          sortableColumn("Price", "Price", sort, setSort, setPage),
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                        ]
                  }
                  rows={(state.data?.items || []).map((product) => (
                    <TableRow key={product.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                      <TableCell className="w-[22%] px-3 py-3 font-medium text-white">{product.name}</TableCell>
                      <TableCell className="w-[42%] max-w-0 px-3 py-3 text-slate-400">
                        <div className="grid min-w-0 grid-cols-[minmax(0,1fr)_auto] items-center gap-3">
                          <span className="min-w-0 truncate">{product.description || "—"}</span>
                          {shouldShowDescriptionDisclosure(product.description) ? (
                            <Button
                              className="h-7 shrink-0 rounded-full border border-[rgba(59,179,255,0.28)] bg-[rgba(18,86,215,0.12)] px-2.5 text-[11px] text-blue-100 hover:bg-[rgba(18,86,215,0.24)] hover:text-white"
                              size="sm"
                              type="button"
                              variant="outline"
                              onClick={() => setDescriptionProduct(product)}
                            >
                              See more
                            </Button>
                          ) : null}
                        </div>
                      </TableCell>
                      <TableCell className="w-[13%] px-3 py-3 text-white">{formatMoney(product.price)}</TableCell>
                      <TableCell className="w-[13%] px-3 py-3 text-slate-400">{formatDate(product.createdAt)}</TableCell>
                      {currentRole === "Admin" ? (
                        <TableCell className="px-3 py-3">
                          <RowActionMenu
                            items={[
                              { label: "Edit", onSelect: () => setEditingProduct(product) },
                              { label: "Delete", destructive: true, onSelect: () => setDeletingProduct(product) },
                            ]}
                          />
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                />
              </div>
              <Pager
                page={page}
                pageSize={pageSize}
                setPage={setPage}
                setPageSize={setPageSize}
                totalPages={state.data?.totalPages || 1}
              />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog open={Boolean(descriptionProduct)} onOpenChange={(open) => !open && setDescriptionProduct(null)}>
        <DialogContent className="w-[min(94vw,620px)]">
          {descriptionProduct ? (
            <>
              <DialogHeader>
                <DialogDescription>Product description</DialogDescription>
                <DialogTitle>{descriptionProduct.name}</DialogTitle>
              </DialogHeader>
              <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] p-4 text-sm leading-6 text-slate-200">
                {descriptionProduct.description || "No description provided."}
              </div>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
      <Dialog open={modal} onOpenChange={setModal}>
        <DialogContent className="w-[min(94vw,560px)]">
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
                await refreshProducts();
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
        <DialogContent className="w-[min(94vw,560px)]">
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
                  await refreshProducts();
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
      <ConfirmationDialog
        open={Boolean(deletingProduct)}
        onOpenChange={(open) => !open && setDeletingProduct(null)}
        title="Delete product?"
        description={
          deletingProduct
            ? `Delete ${deletingProduct.name}? The backend will block this if any active employees are still assigned to the product. Restoring later only restores the product record.`
            : "Delete this product?"
        }
        confirmLabel={deleting ? "Deleting..." : "Delete product"}
        onConfirm={confirmDeleteProduct}
      />
    </Page>
  );
}

function CompaniesPage({ api, currentRole, setWorkspace, toast }) {
  const navigate = useNavigate();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [sort, setSort] = useState({ sortBy: "Name", sortDirection: "asc" });
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [activeCompany, setActiveCompany] = useState(null);
  const [activeContactLeads, setActiveContactLeads] = useState(null);
  const [contactLeadPageSize, setContactLeadPageSize] = useState(operationalPageSize);
  const [companyContactQuery, setCompanyContactQuery] = useState("");
  const deferredCompanyContactQuery = useDeferredValue(companyContactQuery);
  const [companyContactPageSize, setCompanyContactPageSize] = useState(operationalPageSize);
  const [companyContactSort, setCompanyContactSort] = useState({ sortBy: "Name", sortDirection: "asc" });
  const [companyOrderPageSize, setCompanyOrderPageSize] = useState(operationalPageSize);
  const [companyOrderSort, setCompanyOrderSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [modal, setModal] = useState(false);
  const [nclTarget, setNclTarget] = useState(null);
  const [deletingContact, setDeletingContact] = useState(null);
  const [deletingCompany, setDeletingCompany] = useState(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true, error: "" }));

    api
      .getCompanies({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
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

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, deferredQuery, page, pageSize, sort]);

  async function openCompany(company, contactsPage = 1, ordersPage = 1, contactSearch = companyContactQuery) {
    try {
      const isSameCompany = Number(activeCompany?.base?.id) === Number(company.id);
      const normalizedContactSearch = isSameCompany ? contactSearch.trim() : "";

      if (!isSameCompany) {
        setCompanyContactQuery("");
      }

      const [contacts, orders] = await Promise.all([
        currentRole === "SalesRep"
          ? Promise.resolve({ items: [] })
          : api.getContactsByCompany(company.id, {
              page: contactsPage,
              pageSize: companyContactPageSize,
              search: normalizedContactSearch || null,
              ...getSortParams(companyContactSort),
            }).catch(() => ({ items: [], totalPages: 1, page: contactsPage })),
        currentRole === "Admin"
          ? api.getOrdersByCompany(company.id, {
              page: ordersPage,
              pageSize: companyOrderPageSize,
              ...getSortParams(companyOrderSort),
            }).catch(() => ({ items: [], totalPages: 1, page: ordersPage }))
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

  async function refreshCompanyDetails() {
    if (!activeCompany?.base) {
      return;
    }

    await openCompany(
      activeCompany.base,
      activeCompany.contacts.page || 1,
      activeCompany.orders.page || 1,
      companyContactQuery
    );
  }

  async function openContactLeads(contact, targetPage = 1) {
    setActiveContactLeads({
      contact,
      data: null,
      error: "",
      loading: true,
      page: targetPage,
    });

    try {
      const data = await api.getContactLeadHistory(contact.id, {
        page: targetPage,
        pageSize: contactLeadPageSize,
      });
      setActiveContactLeads({
        contact,
        data,
        error: "",
        loading: false,
        page: targetPage,
      });
    } catch (error) {
      setActiveContactLeads({
        contact,
        data: null,
        error: error instanceof Error ? error.message : String(error),
        loading: false,
        page: targetPage,
      });
    }
  }

  useEffect(() => {
    if (!activeContactLeads?.contact) {
      return;
    }

    openContactLeads(activeContactLeads.contact, 1);
  }, [contactLeadPageSize]);

  function viewContactLead(lead) {
    const leadSearch = activeContactLeads.contact.name;

    setWorkspace((current) => ({
      ...current,
      focusEmployee: {
        id: lead.salesRepId,
        name: lead.salesRepName,
        role: "SalesRep",
      },
      focusEmployeeId: lead.salesRepId,
    }));
    setActiveContactLeads(null);
    setActiveCompany(null);
    navigate(`/leads?leadId=${lead.leadId}&search=${encodeURIComponent(leadSearch)}`);
  }

  function softDeleteContact(contact) {
    if (currentRole !== "Admin") {
      toast.show("Only admins can delete contacts.", "danger");
      return;
    }

    setDeletingContact(contact);
  }

  async function confirmDeleteContact() {
    if (!deletingContact) {
      return;
    }

    setDeleting(true);
    try {
      await api.softDeleteContact(deletingContact.id);
      toast.show("Contact deleted.");
      setDeletingContact(null);
      await refreshCompanyDetails();
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDeleting(false);
    }
  }

  function softDeleteCompany(company) {
    if (currentRole !== "Admin") {
      toast.show("Only admins can delete companies.", "danger");
      return;
    }

    setDeletingCompany(company);
  }

  async function confirmDeleteCompany() {
    if (!deletingCompany) {
      return;
    }

    setDeleting(true);
    try {
      await api.softDeleteCompany(deletingCompany.id);
      toast.show("Company deleted.");
      setDeletingCompany(null);
      setActiveCompany((current) =>
        Number(current?.base?.id) === Number(deletingCompany.id) ? null : current
      );

      const refreshed = await api.getCompanies({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
      });
      if (!(refreshed.items || []).length && page > 1) {
        setPage(page - 1);
      } else {
        setState({ data: refreshed, error: "", loading: false });
      }
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDeleting(false);
    }
  }

  useEffect(() => {
    if (!activeCompany || currentRole === "SalesRep") {
      return undefined;
    }

    let active = true;
    api
      .getContactsByCompany(activeCompany.base.id, {
        page: 1,
        pageSize: companyContactPageSize,
        search: deferredCompanyContactQuery.trim() || null,
        ...getSortParams(companyContactSort),
      })
      .then((contacts) => {
        if (!active) {
          return;
        }

        setActiveCompany((current) =>
          current && Number(current.base.id) === Number(activeCompany.base.id)
            ? { ...current, contacts }
            : current
        );
      })
      .catch((error) => {
        if (active) {
          toast.show(error instanceof Error ? error.message : String(error), "danger");
        }
      });

    return () => {
      active = false;
    };
  }, [
    api,
    activeCompany?.base?.id,
    companyContactPageSize,
    companyContactSort,
    currentRole,
    deferredCompanyContactQuery,
    toast,
  ]);

  useEffect(() => {
    if (!activeCompany || currentRole !== "Admin") {
      return undefined;
    }

    let active = true;
    api
      .getOrdersByCompany(activeCompany.base.id, {
        page: 1,
        pageSize: companyOrderPageSize,
        ...getSortParams(companyOrderSort),
      })
      .then((orders) => {
        if (!active) {
          return;
        }

        setActiveCompany((current) =>
          current && Number(current.base.id) === Number(activeCompany.base.id)
            ? { ...current, orders }
            : current
        );
      })
      .catch((error) => {
        if (active) {
          toast.show(error instanceof Error ? error.message : String(error), "danger");
        }
      });

    return () => {
      active = false;
    };
  }, [api, activeCompany?.base?.id, companyOrderPageSize, companyOrderSort, currentRole, toast]);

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
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Accounts", description: "Browse company coverage", icon: Building2 },
              { label: "Contacts", description: "Open details for people", icon: Users },
              { label: "Revenue context", description: "Admin detail includes orders", icon: ShoppingCart },
            ]}
          />
          <TableCard
            title="Company directory"
            className="w-full max-w-[1280px] border-white/8 shadow-none"
            action={
              <div className="flex w-full flex-col gap-2 sm:w-auto sm:flex-row sm:items-center">
                <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[260px]">
                  <InputGroupAddon>
                    <Search className="h-3.5 w-3.5" />
                  </InputGroupAddon>
                  <InputGroupInput
                    className="h-8 text-xs text-white placeholder:text-slate-500"
                    placeholder="Search companies"
                    value={query}
                    onChange={(event) => setQuery(event.target.value)}
                  />
                </InputGroup>
              </div>
            }
          >
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <div className="grid grid-cols-2 gap-2 sm:hidden">
                {(state.data?.items || []).map((company) => (
                  <Card key={company.id} size="sm">
                    <CardContent className="space-y-1.5 px-2.5 py-2.5">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="truncate text-xs font-medium text-white">{company.name}</p>
                          <p className="truncate text-[10px] text-slate-400">{formatIndustry(company.industry)}</p>
                        </div>
                        <p className="shrink-0 text-[10px] text-slate-400">{formatDate(company.createdAt)}</p>
                      </div>
                      {currentRole === "SalesRep" ? null : (
                        <div className="flex justify-end">
                          <RowActionMenu
                            items={[
                              { label: "Details", onSelect: () => openCompany(company) },
                              currentRole === "Admin"
                                ? {
                                    label: "Delete",
                                    destructive: true,
                                    onSelect: () => softDeleteCompany(company),
                                  }
                                : null,
                            ]}
                          />
                        </div>
                      )}
                    </CardContent>
                  </Card>
                ))}
              </div>
              <div className="hidden sm:block">
                <RowTable
                  columns={
                    currentRole === "SalesRep"
                      ? [
                          sortableColumn("Company", "Name", sort, setSort, setPage),
                          "Industry",
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                        ]
                      : [
                          sortableColumn("Company", "Name", sort, setSort, setPage),
                          "Industry",
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                          "Actions",
                        ]
                  }
                  rows={(state.data?.items || []).map((company) => (
                    <TableRow key={company.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                      <TableCell className="px-3 py-3 font-medium text-white">{company.name}</TableCell>
                      <TableCell className="px-3 py-3 text-slate-400">{formatIndustry(company.industry)}</TableCell>
                      <TableCell className="px-3 py-3 text-slate-400">{formatDate(company.createdAt)}</TableCell>
                      {currentRole === "SalesRep" ? null : (
                        <TableCell className="px-3 py-3">
                          <RowActionMenu
                            items={[
                              { label: "Detail", onSelect: () => openCompany(company) },
                              currentRole === "Admin"
                                ? {
                                    label: "Delete",
                                    destructive: true,
                                    onSelect: () => softDeleteCompany(company),
                                  }
                                : null,
                            ]}
                          />
                        </TableCell>
                      )}
                    </TableRow>
                  ))}
                />
              </div>
              <Pager
                page={page}
                pageSize={pageSize}
                setPage={setPage}
                setPageSize={setPageSize}
                totalPages={state.data?.totalPages || 1}
              />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog
        open={Boolean(activeCompany)}
        onOpenChange={(open) => {
          if (!open) {
            setActiveCompany(null);
            setActiveContactLeads(null);
          }
        }}
      >
        <DialogContent
          className={cn(
            "max-h-[90vh] overflow-y-auto sm:max-w-none",
            currentRole === "Admin" ? "!w-[min(98vw,1560px)]" : "!w-[min(96vw,940px)]"
          )}
        >
          {activeCompany ? (
            <>
              <DialogHeader>
                <DialogDescription>Company detail</DialogDescription>
                <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                  <div className="min-w-0">
                    <DialogTitle>{activeCompany.base.name}</DialogTitle>
                    <DialogDescription>{formatIndustry(activeCompany.base.industry)}</DialogDescription>
                  </div>
                  <div className="flex w-full flex-col gap-2 sm:w-auto sm:flex-row">
                    <Button
                      className="w-full sm:w-auto"
                      size="sm"
                      type="button"
                      variant="outline"
                      onClick={() =>
                        setNclTarget({
                          companyId: activeCompany.base.id,
                          label: activeCompany.base.name,
                          type: "company",
                        })
                      }
                    >
                      <PhoneOff className="h-4 w-4" />
                      Add company to NCL
                    </Button>
                    {currentRole === "Admin" ? (
                      <Button
                        className="w-full text-red-400 hover:bg-red-500/20 hover:text-red-300 sm:w-auto"
                        size="sm"
                        type="button"
                        variant="ghost"
                        onClick={() => softDeleteCompany(activeCompany.base)}
                      >
                        <Trash2 className="h-4 w-4" />
                        Delete
                      </Button>
                    ) : null}
                  </div>
                </div>
              </DialogHeader>
              <div
                className={cn(
                  "mx-auto grid w-full gap-4",
                  currentRole === "Admin"
                    ? "max-w-[1460px] lg:grid-cols-[minmax(0,2fr)_minmax(320px,1fr)]"
                    : "max-w-[880px]"
                )}
              >
                <TableCard
                  title="Contacts"
                  action={
                    currentRole === "SalesRep" ? null : (
                      <div className="flex w-full flex-col gap-2 lg:w-auto lg:flex-row lg:items-center">
                        <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] lg:w-[240px]">
                          <InputGroupAddon>
                            <Search className="h-3.5 w-3.5" />
                          </InputGroupAddon>
                          <InputGroupInput
                            className="h-8 text-xs text-white placeholder:text-slate-500"
                            placeholder="Search contacts"
                            value={companyContactQuery}
                            onChange={(event) => setCompanyContactQuery(event.target.value)}
                          />
                        </InputGroup>
                      </div>
                    )
                  }
                >
                  {currentRole === "SalesRep" ? (
                    <p className="text-xs text-[var(--muted-foreground)]">
                      Contacts are not directly accessible for sales reps in this view.
                    </p>
                  ) : activeCompany.contacts.items?.length ? (
                    <>
                      <div className="space-y-2 lg:hidden">
                        {activeCompany.contacts.items.map((contact) => (
                          <Card key={contact.id} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                            <CardContent className="space-y-1 px-3 py-3">
                              <div className="flex items-start justify-between gap-3">
                                <div className="min-w-0">
                                  <p className="truncate text-sm font-medium text-white">{contact.name}</p>
                                  <p className="truncate text-xs text-[var(--muted-foreground)]">
                                    {contact.email}
                                    {contact.phone ? ` · ${contact.phone}` : ""}
                                  </p>
                                </div>
                                <div className="flex shrink-0 items-center gap-1">
                                  <Button
                                    aria-label="View contact leads"
                                    size="icon-sm"
                                    type="button"
                                    variant="ghost"
                                    onClick={() => openContactLeads(contact)}
                                  >
                                    <ArrowRight className="h-4 w-4" />
                                  </Button>
                                  <Button
                                    aria-label="Add contact to no-call list"
                                    size="icon-sm"
                                    type="button"
                                    variant="ghost"
                                    onClick={() =>
                                      setNclTarget({
                                        contactId: contact.id,
                                        label: contact.name,
                                        subtitle: contact.email,
                                        type: "contact",
                                      })
                                    }
                                  >
                                    <PhoneOff className="h-4 w-4" />
                                  </Button>
                                  {currentRole === "Admin" ? (
                                    <Button
                                      aria-label="Delete contact"
                                      className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                      size="icon-sm"
                                      type="button"
                                      variant="ghost"
                                      onClick={() => softDeleteContact(contact)}
                                    >
                                      <Trash2 className="h-[18px] w-[18px]" />
                                    </Button>
                                  ) : null}
                                </div>
                              </div>
                            </CardContent>
                          </Card>
                        ))}
                      </div>
                      <div className="hidden lg:block">
                        <RowTable
                          columns={[
                            sortableColumn(
                              "Contact",
                              "Name",
                              companyContactSort,
                              setCompanyContactSort
                            ),
                            "Email",
                            "Phone",
                            "Actions",
                          ]}
                          rows={activeCompany.contacts.items.map((contact) => (
                            <TableRow key={contact.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                              <TableCell className="max-w-[180px] truncate px-3 py-3 font-medium text-white">{contact.name}</TableCell>
                              <TableCell className="max-w-[260px] truncate px-3 py-3 text-slate-400">{contact.email}</TableCell>
                              <TableCell className="max-w-[140px] truncate px-3 py-3 text-slate-400">{contact.phone || "—"}</TableCell>
                              <TableCell className="px-3 py-3">
                                <RowActionMenu
                                  items={[
                                    {
                                      label: "Details",
                                      onSelect: () => openContactLeads(contact),
                                    },
                                    {
                                      label: "Add to NCL",
                                      icon: <PhoneOff className="h-4 w-4" />,
                                      onSelect: () =>
                                        setNclTarget({
                                          contactId: contact.id,
                                          label: contact.name,
                                          subtitle: contact.email,
                                          type: "contact",
                                        }),
                                    },
                                    currentRole === "Admin"
                                      ? {
                                          label: "Delete",
                                          destructive: true,
                                          onSelect: () => softDeleteContact(contact),
                                        }
                                      : null,
                                  ]}
                                />
                              </TableCell>
                            </TableRow>
                          ))}
                        />
                        <Pager
                          page={activeCompany.contacts.page || 1}
                          pageSize={companyContactPageSize}
                          setPage={(next) =>
                            openCompany(
                              activeCompany.base,
                              typeof next === "function" ? next(activeCompany.contacts.page || 1) : next,
                              activeCompany.orders.page || 1,
                              companyContactQuery
                            )
                          }
                          setPageSize={setCompanyContactPageSize}
                          totalPages={activeCompany.contacts.totalPages || 1}
                        />
                      </div>
                      <Pager
                        className="lg:hidden"
                        page={activeCompany.contacts.page || 1}
                        pageSize={companyContactPageSize}
                        setPage={(next) =>
                          openCompany(
                            activeCompany.base,
                            typeof next === "function" ? next(activeCompany.contacts.page || 1) : next,
                            activeCompany.orders.page || 1,
                            companyContactQuery
                          )
                        }
                        setPageSize={setCompanyContactPageSize}
                        totalPages={activeCompany.contacts.totalPages || 1}
                      />
                    </>
                  ) : (
                    <p className="text-xs text-[var(--muted-foreground)]">
                      {companyContactQuery.trim() ? "No contacts match this search." : "No contacts returned."}
                    </p>
                  )}
                </TableCard>
                {currentRole === "Admin" ? (
                  <TableCard title="Company orders">
                    {activeCompany.orders.items?.length ? (
                      <>
                        <div className="space-y-2 lg:hidden">
                          {activeCompany.orders.items.map((order) => (
                            <Card key={order.id} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                              <CardContent className="space-y-1 px-3 py-3">
                                <p className="text-sm font-medium text-white">Order #{order.id}</p>
                                <p className="text-xs text-[var(--muted-foreground)]">
                                  {order.leadName} · {formatMoney(order.totalAmount)}
                                </p>
                              </CardContent>
                            </Card>
                          ))}
                        </div>
                        <div className="hidden lg:block">
                          <RowTable
                            columns={[
                              sortableColumn("Order", "OrderId", companyOrderSort, setCompanyOrderSort),
                              "Lead",
                              sortableColumn("Total", "TotalAmount", companyOrderSort, setCompanyOrderSort),
                            ]}
                            rows={activeCompany.orders.items.map((order) => (
                              <TableRow key={order.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                                <TableCell className="px-3 py-3 font-medium text-white">#{order.id}</TableCell>
                                <TableCell className="max-w-[320px] truncate px-3 py-3 text-slate-400">{order.leadName}</TableCell>
                                <TableCell className="px-3 py-3 text-slate-400">{formatMoney(order.totalAmount)}</TableCell>
                              </TableRow>
                            ))}
                          />
                          <Pager
                            page={activeCompany.orders.page || 1}
                            pageSize={companyOrderPageSize}
                            setPage={(next) =>
                              openCompany(
                                activeCompany.base,
                                activeCompany.contacts.page || 1,
                                typeof next === "function" ? next(activeCompany.orders.page || 1) : next
                              )
                            }
                            setPageSize={setCompanyOrderPageSize}
                            totalPages={activeCompany.orders.totalPages || 1}
                          />
                        </div>
                        <Pager
                          className="lg:hidden"
                          page={activeCompany.orders.page || 1}
                          pageSize={companyOrderPageSize}
                          setPage={(next) =>
                            openCompany(
                              activeCompany.base,
                              activeCompany.contacts.page || 1,
                              typeof next === "function" ? next(activeCompany.orders.page || 1) : next
                            )
                          }
                          setPageSize={setCompanyOrderPageSize}
                          totalPages={activeCompany.orders.totalPages || 1}
                        />
                      </>
                    ) : (
                      <p className="text-xs text-[var(--muted-foreground)]">No company orders returned.</p>
                    )}
                  </TableCard>
                ) : null}
              </div>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
      <Dialog open={Boolean(activeContactLeads)} onOpenChange={(open) => !open && setActiveContactLeads(null)}>
        <DialogContent className="max-h-[88vh] !w-[96vw] !max-w-[96vw] overflow-x-hidden overflow-y-auto lg:!max-w-[624px]">
          {activeContactLeads ? (
            <>
              <DialogHeader>
                <DialogDescription>Contact lead history</DialogDescription>
                <DialogTitle>{activeContactLeads.contact.name}</DialogTitle>
                <DialogDescription>
                  {activeContactLeads.contact.email}
                  {activeContactLeads.contact.phone ? ` · ${activeContactLeads.contact.phone}` : ""}
                </DialogDescription>
              </DialogHeader>
              {activeContactLeads.error ? (
                <Alert className="border-red-400/20 bg-red-500/10 text-red-50">
                  <AlertTitle>Lead history unavailable</AlertTitle>
                  <AlertDescription>{activeContactLeads.error}</AlertDescription>
                </Alert>
              ) : (
                <DataShell loading={activeContactLeads.loading} skeleton={<Skeleton className="h-[260px]" />}>
                  <div className="space-y-2 lg:hidden">
                    {(activeContactLeads.data?.items || []).map((item) => (
                      <Card key={item.leadId} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                        <CardContent className="space-y-1.5 px-3 py-3">
                          <div className="flex items-start justify-between gap-2">
                            <div className="min-w-0">
                              <p className="truncate text-sm font-medium text-white">{item.salesRepName}</p>
                              <p className="text-xs text-[var(--muted-foreground)]">{formatPursuitPeriod(item)}</p>
                            </div>
                            <span className={cn("inline-flex items-center gap-1 text-xs font-medium", item.isWon ? "text-emerald-300" : "text-slate-400")}>
                              {item.isWon ? <CheckCircle2 className="h-4 w-4" /> : <XCircle className="h-4 w-4" />}
                              {item.isWon ? "Yes" : "No"}
                            </span>
                          </div>
                          {currentRole === "Admin" ? (
                            <Button
                              className="w-full"
                              size="sm"
                              type="button"
                              variant="secondary"
                              onClick={() => viewContactLead(item)}
                            >
                              <ArrowRight className="h-4 w-4" />
                              View lead
                            </Button>
                          ) : null}
                        </CardContent>
                      </Card>
                    ))}
                  </div>
                  <div className="hidden lg:block">
                    <RowTable
                      columns={
                        currentRole === "Admin"
                          ? [
                              "Pursued by",
                              "Pursuit period",
                              { label: "Won", className: "w-[92px]" },
                              { label: "Actions", className: "w-[72px] text-right" },
                            ]
                          : ["Pursued by", "Pursuit period", { label: "Won", className: "w-[92px]" }]
                      }
                      emptyMessage="No leads returned for this contact."
                      rows={(activeContactLeads.data?.items || []).map((item) => (
                        <TableRow key={item.leadId} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                          <TableCell className="px-3 py-3 font-medium text-white">{item.salesRepName}</TableCell>
                          <TableCell className="px-3 py-3 text-slate-400">{formatPursuitPeriod(item)}</TableCell>
                          <TableCell className="px-3 py-3">
                            <span className={cn("inline-flex items-center gap-1 text-xs", item.isWon ? "text-emerald-300" : "text-slate-500")}>
                              {item.isWon ? <CheckCircle2 className="h-4 w-4" /> : <XCircle className="h-4 w-4" />}
                              {item.isWon ? "Yes" : "No"}
                            </span>
                          </TableCell>
                          {currentRole === "Admin" ? (
                            <TableCell className="px-3 py-3 text-right">
                              <RowActionMenu
                                items={[
                                  {
                                    label: "View lead",
                                    icon: <ArrowRight className="h-4 w-4" />,
                                    onSelect: () => viewContactLead(item),
                                  },
                                ]}
                              />
                            </TableCell>
                          ) : null}
                        </TableRow>
                      ))}
                    />
                  </div>
                  <Pager
                    page={activeContactLeads.page || 1}
                    pageSize={contactLeadPageSize}
                    setPage={(next) =>
                      openContactLeads(
                        activeContactLeads.contact,
                        typeof next === "function" ? next(activeContactLeads.page || 1) : next
                      )
                    }
                    setPageSize={setContactLeadPageSize}
                    totalPages={activeContactLeads.data?.totalPages || 1}
                  />
                </DataShell>
              )}
            </>
          ) : null}
        </DialogContent>
      </Dialog>
      <CreateCompanyDialog api={api} modal={modal} setModal={setModal} toast={toast} onRefresh={async () => {
        const data = await api.getCompanies({
          page,
          pageSize,
          search: deferredQuery.trim() || null,
          ...getSortParams(sort),
        });
        setState({ data, error: "", loading: false });
      }} />
      <NoCallEntryDialog
        api={api}
        target={nclTarget}
        setTarget={setNclTarget}
        toast={toast}
        onRefresh={refreshCompanyDetails}
      />
      <ConfirmationDialog
        open={Boolean(deletingContact)}
        onOpenChange={(open) => !open && setDeletingContact(null)}
        title="Delete contact?"
        description={
          deletingContact
            ? `Delete ${deletingContact.name}? Related leads, follow-ups, and orders will be removed from operational views. Restoring this contact later does not automatically restore those operational references.`
            : "Delete this contact?"
        }
        confirmLabel={deleting ? "Deleting..." : "Delete contact"}
        onConfirm={confirmDeleteContact}
      />
      <ConfirmationDialog
        open={Boolean(deletingCompany)}
        onOpenChange={(open) => !open && setDeletingCompany(null)}
        title="Delete company?"
        description={
          deletingCompany
            ? `Delete ${deletingCompany.name}? Related contacts, leads, follow-ups, and orders will be removed from operational views. Restoring this company later does not automatically restore those operational references.`
            : "Delete this company?"
        }
        confirmLabel={deleting ? "Deleting..." : "Delete company"}
        onConfirm={confirmDeleteCompany}
      />
    </Page>
  );
}

function CreateCompanyDialog({ api, modal, onRefresh, setModal, toast }) {
  const [saving, setSaving] = useState(false);
  const [industry, setIndustry] = useState("0");

  useEffect(() => {
    if (modal) {
      setIndustry("0");
    }
  }, [modal]);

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
            const selectedIndustry = Number(formData.get("industry"));
            setSaving(true);
            try {
              await api.createCompany({
                customIndustryName:
                  selectedIndustry === 4 ? formData.get("customIndustryName") : null,
                industry: selectedIndustry,
                name: formData.get("name"),
              });
              setModal(false);
              toast.show("Company created.");
              await onRefresh();
            } catch (error) {
              const message = error instanceof Error ? error.message : String(error);
              toast.show(
                message === softDeletedCompanyError
                  ? `Failed to create company. ${softDeletedCompanyError}`
                  : message,
                "danger"
              );
            } finally {
              setSaving(false);
            }
          }}
        >
          <Field label="Name">
            <Input name="name" required />
          </Field>
          <Field label="Industry">
            <SelectField
              name="industry"
              value={industry}
              onChange={(event) => setIndustry(event.target.value)}
            >
              {industries.map((industry) => (
                <option key={industry.value} value={industry.value}>
                  {industry.label}
                </option>
              ))}
            </SelectField>
          </Field>
          {Number(industry) === 4 ? (
            <Field label="Custom industry">
              <Input name="customIndustryName" placeholder="e.g. Biotechnology" required />
            </Field>
          ) : null}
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

function NoCallEntryDialog({ api, target, onRefresh, setTarget, toast }) {
  const [saving, setSaving] = useState(false);

  return (
    <Dialog open={Boolean(target)} onOpenChange={(open) => !open && setTarget(null)}>
      <DialogContent className="w-[min(94vw,520px)]">
        {target ? (
          <>
            <DialogHeader>
              <DialogDescription>No-call compliance</DialogDescription>
              <DialogTitle>Add {target.type} to NCL</DialogTitle>
              <DialogDescription>
                {target.label}
                {target.subtitle ? ` · ${target.subtitle}` : ""}
              </DialogDescription>
            </DialogHeader>
            <Alert className="border-sky-300/20 bg-sky-400/10 text-sky-50">
              <PhoneOff className="h-4 w-4" />
              <AlertTitle>Restriction becomes active immediately</AlertTitle>
              <AlertDescription>
                Future lead creation or follow-up workflows for this target will be blocked by backend compliance checks.
              </AlertDescription>
            </Alert>
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const formData = new FormData(event.currentTarget);
                setSaving(true);
                try {
                  await api.addNoCallListEntry({
                    companyId: target.companyId || null,
                    contactId: target.contactId || null,
                    reason: formData.get("reason"),
                  });
                  toast.show("No-call entry added.");
                  setTarget(null);
                  await onRefresh?.();
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Reason">
                <Textarea
                  className="min-h-24"
                  name="reason"
                  placeholder="Legal request, explicit refusal, compliance escalation..."
                  required
                />
              </Field>
              <div className="flex justify-end gap-3">
                <Button variant="ghost" type="button" onClick={() => setTarget(null)}>
                  Cancel
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Adding..." : "Add to NCL"}
                </Button>
              </div>
            </form>
          </>
        ) : null}
      </DialogContent>
    </Dialog>
  );
}

function NoCallPage({ api, currentRole, toast }) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [sort, setSort] = useState({ sortBy: "Entity", sortDirection: "asc" });
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [removingEntry, setRemovingEntry] = useState(null);
  const [removing, setRemoving] = useState(false);

  async function removeEntry(entry) {
    setRemovingEntry(entry);
  }

  async function confirmRemoveEntry() {
    if (!removingEntry) {
      return;
    }

    setRemoving(true);
    try {
      await api.hardDeleteNoCallListEntry(removingEntry.id);
      toast.show("No-call entry removed.");
      const data = await api.getNoCallList({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
      });
      setState({ data, error: "", loading: false });
      setRemovingEntry(null);
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setRemoving(false);
    }
  }

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    api
      .getNoCallList({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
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

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, deferredQuery, page, pageSize, sort]);

  return (
    <Page
      title="No-call compliance"
      description=""
    >
      {state.error ? (
        <EmptyState title="No-call list unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Compliance", description: "Blocked outreach targets", icon: PhoneOff },
              { label: "Expiration", description: "Review active restrictions", icon: CalendarDays },
              { label: "Audit trail", description: "Track who added entries", icon: ClipboardList },
            ]}
          />
          <TableCard
            title="Blocked contacts and companies"
            className="w-full max-w-[1280px] border-white/8 shadow-none"
            action={
              <div className="flex w-full flex-col gap-2 sm:w-auto sm:flex-row sm:items-center">
                <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[240px]">
                  <InputGroupAddon>
                    <Search className="h-3.5 w-3.5" />
                  </InputGroupAddon>
                  <InputGroupInput
                    className="h-8 text-xs text-white placeholder:text-slate-500"
                    placeholder="Search entries"
                    value={query}
                    onChange={(event) => setQuery(event.target.value)}
                  />
                </InputGroup>
              </div>
            }
          >
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <div className="space-y-2 sm:hidden">
              {(state.data?.items || []).map((entry) => (
                <Card key={entry.id} size="sm">
                  <CardContent className="space-y-1.5 px-2.5 py-2.5">
                    <div className="flex items-start justify-between gap-2">
                      <div className="min-w-0">
                        <p className="truncate text-xs font-medium text-white">{entry.contactName || entry.companyName || "Unknown"}</p>
                        <p className="truncate text-[10px] text-slate-400">{entry.contactEmail || "—"}</p>
                      </div>
                      <p className="shrink-0 text-[10px] text-slate-400">{formatDate(entry.createdAt)}</p>
                    </div>
                    <p className="line-clamp-2 text-[10px] text-slate-400">{entry.reason}</p>
                    <div className="flex items-center justify-between gap-2 text-[10px] text-slate-400">
                      <span>{formatDate(entry.expiresAt)}</span>
                      <span className="truncate">{entry.createdByEmail || `Employee #${entry.createdBy}`}</span>
                    </div>
                    {currentRole === "Admin" ? (
                      <div className="flex justify-end">
                        <Button
                          className="h-7 px-2 text-[10px] text-red-400 hover:bg-red-500/20 hover:text-red-300"
                          size="sm"
                          type="button"
                          variant="ghost"
                          onClick={() => removeEntry(entry)}
                        >
                          Remove
                        </Button>
                      </div>
                    ) : null}
                  </CardContent>
                </Card>
              ))}
            </div>
            <div className="hidden sm:block">
              <RowTable
                columns={
                  currentRole === "Admin"
                    ? [
                        sortableColumn("Entity", "Entity", sort, setSort, setPage),
                        "Reason",
                        sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                        "Expires",
                        "Created by",
                        "Actions",
                      ]
                    : [
                        sortableColumn("Entity", "Entity", sort, setSort, setPage),
                        "Reason",
                        sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                        "Expires",
                        "Created by",
                      ]
                }
                rows={(state.data?.items || []).map((entry) => (
                  <TableRow key={entry.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                    <TableCell className="px-3 py-3">
                      <div className="space-y-0.5">
                        <p className="font-medium text-white">{entry.contactName || entry.companyName || "Unknown"}</p>
                        <p className="text-sm text-slate-400">{entry.contactEmail || "—"}</p>
                      </div>
                    </TableCell>
                    <TableCell className="max-w-sm px-3 py-3 text-slate-400 whitespace-normal">{entry.reason}</TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">{formatDate(entry.createdAt)}</TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">{formatDate(entry.expiresAt)}</TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">
                      {entry.createdByEmail || `Employee #${entry.createdBy}`}
                    </TableCell>
                    {currentRole === "Admin" ? (
                      <TableCell className="px-3 py-3">
                        <Button
                          aria-label="Remove no-call entry"
                          className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                          size="icon-sm"
                          type="button"
                          variant="ghost"
                          onClick={() => removeEntry(entry)}
                        >
                          <Trash2 className="h-[18px] w-[18px]" />
                        </Button>
                      </TableCell>
                    ) : null}
                  </TableRow>
                ))}
              />
            </div>
            <Pager
              page={page}
              pageSize={pageSize}
              setPage={setPage}
              setPageSize={setPageSize}
              totalPages={state.data?.totalPages || 1}
            />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog open={Boolean(removingEntry)} onOpenChange={(open) => !open && setRemovingEntry(null)}>
        <DialogContent className="w-[min(94vw,480px)]">
          {removingEntry ? (
            <>
              <DialogHeader>
                <DialogDescription>No-call compliance</DialogDescription>
                <DialogTitle>Remove NCL entry?</DialogTitle>
                <DialogDescription>
                  {removingEntry.contactName || removingEntry.companyName || "This entry"} will no longer block outreach.
                </DialogDescription>
              </DialogHeader>
              <Alert className="border-red-400/20 bg-red-500/10 text-red-50">
                <Trash2 className="h-4 w-4" />
                <AlertTitle>Compliance restriction will be removed</AlertTitle>
                <AlertDescription>
                  Future lead creation checks can pass for this target unless another active NCL entry exists.
                </AlertDescription>
              </Alert>
              <DialogFooter>
                <Button variant="ghost" type="button" onClick={() => setRemovingEntry(null)}>
                  Cancel
                </Button>
                <Button
                  className="bg-red-500 text-white hover:bg-red-400"
                  disabled={removing}
                  type="button"
                  onClick={confirmRemoveEntry}
                >
                  {removing ? "Removing..." : "Remove entry"}
                </Button>
              </DialogFooter>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
    </Page>
  );
}

function getArchiveRecordTitle(entityKey, item) {
  if (!item) {
    return "this record";
  }

  if (entityKey === "orders") {
    return `Order #${item.id}`;
  }

  if (entityKey === "leads") {
    return `${item.contactName}'s lead`;
  }

  return item.name || item.contactName || item.leadName || `Record #${item.id}`;
}

function getArchiveRestoreImpact(entityKey) {
  if (entityKey === "employees") {
    return "Reactivation makes the employee available to active team workflows again. Operational references removed during deletion are not rebuilt automatically.";
  }

  return "Restore clears the archive marker on this record only. Operational references that were soft-deleted during the original deletion are not restored automatically.";
}

function getArchiveHardDeleteImpact(entityKey) {
  return {
    companies:
      "This permanently deletes the company and hard-deletes its related contacts, leads, follow-ups, orders, and order items. Operational lists and recalculated analytics can change immediately. This cannot be undone.",
    contacts:
      "This permanently deletes the contact and hard-deletes related leads, follow-ups, orders, and order items. Operational lists and recalculated analytics can change immediately. This cannot be undone.",
    employees:
      "This permanently deletes the inactive employee and operational references tied to them. Stored reports or written summaries can still contain historical text, but operational data and derived analytics will change. This cannot be undone.",
    leads:
      "This permanently deletes the lead and hard-deletes related follow-ups, orders, and order items. Operational lists and recalculated analytics can change immediately. This cannot be undone.",
    orders:
      "This permanently deletes the order and its line items. Revenue analytics, leaderboard inputs, and operational order views can change immediately. This cannot be undone.",
    products:
      "This permanently deletes the product after the backend confirms no active employees are assigned to it, and hard-deletes order items that reference it. Order totals and revenue analytics can change immediately. This cannot be undone.",
  }[entityKey];
}

function getArchiveDefaultSort(entityKey) {
  return {
    companies: { sortBy: "Name", sortDirection: "asc" },
    contacts: { sortBy: "Name", sortDirection: "asc" },
    employees: { sortBy: "Name", sortDirection: "asc" },
    leads: { sortBy: "CreatedAt", sortDirection: "desc" },
    orders: { sortBy: "CreatedAt", sortDirection: "desc" },
    products: { sortBy: "CreatedAt", sortDirection: "desc" },
  }[entityKey] || defaultSort;
}

function getArchiveTableColumns(entityKey, sort, setSort, setPage) {
  return {
    companies: [
      sortableColumn("Company", "Name", sort, setSort, setPage),
      "Industry",
      sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
      "Actions",
    ],
    contacts: [
      sortableColumn("Contact", "Name", sort, setSort, setPage),
      "Company",
      sortableColumn("Last contacted", "LastContactedOn", sort, setSort, setPage, "desc"),
      "Actions",
    ],
    employees: [
      sortableColumn("Employee", "Name", sort, setSort, setPage),
      "Role",
      "Manager",
      "Product",
      "Actions",
    ],
    leads: [
      "Lead",
      "Company",
      sortableColumn("Status", "Status", sort, setSort, setPage),
      sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
      "Actions",
    ],
    orders: [
      sortableColumn("Order", "OrderId", sort, setSort, setPage, "desc"),
      "Lead",
      "Sales rep",
      sortableColumn("Total", "TotalAmount", sort, setSort, setPage, "desc"),
      "Actions",
    ],
    products: [
      sortableColumn("Product", "Name", sort, setSort, setPage),
      sortableColumn("Price", "Price", sort, setSort, setPage, "desc"),
      sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
      "Actions",
    ],
  }[entityKey];
}

function getArchiveRecordMeta(entityKey, item) {
  if (entityKey === "companies") {
    return [formatCompanyIndustry(item), formatDate(item.createdAt)];
  }

  if (entityKey === "contacts") {
    return [item.companyName, item.lastContactedOn ? formatDate(item.lastContactedOn) : "No contact logged"];
  }

  if (entityKey === "employees") {
    return [formatRole(normalizeRole(item.role)), item.managerName || "No manager", item.currentProductName || "No product"];
  }

  if (entityKey === "leads") {
    return [item.companyName, formatLeadStatus(item.status), formatDate(item.createdAt)];
  }

  if (entityKey === "orders") {
    return [item.leadName, item.salesRepName, formatMoneyFixed(item.totalAmount)];
  }

  return [formatMoney(item.price), formatDate(item.createdAt)];
}

function ArchivePage({ api, currentRole, toast }) {
  const archiveEntities = useMemo(
    () => [
      {
        key: "companies",
        label: "Companies",
        list: api.getDeletedCompanies,
        restore: api.restoreCompany,
        restoreLabel: "Restore record",
        hardDelete: api.hardDeleteCompany,
      },
      {
        key: "contacts",
        label: "Contacts",
        list: api.getDeletedContacts,
        restore: api.restoreContact,
        restoreLabel: "Restore record",
        hardDelete: api.hardDeleteContact,
      },
      {
        key: "leads",
        label: "Leads",
        list: api.getDeletedLeads,
        restore: api.restoreLead,
        restoreLabel: "Restore record",
        hardDelete: api.hardDeleteLead,
      },
      {
        key: "orders",
        label: "Orders",
        list: api.getDeletedOrders,
        restore: api.restoreOrder,
        restoreLabel: "Restore record",
        hardDelete: api.hardDeleteOrder,
      },
      {
        key: "products",
        label: "Products",
        list: api.getDeletedProducts,
        restore: api.restoreProduct,
        restoreLabel: "Restore record",
        hardDelete: api.hardDeleteProduct,
      },
      {
        key: "employees",
        label: "Employees",
        list: api.getInactiveEmployees,
        restore: api.reactivateEmployee,
        restoreLabel: "Reactivate",
        hardDelete: api.hardDeleteEmployee,
      },
    ],
    [api]
  );
  const [entityKey, setEntityKey] = useState("companies");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [sort, setSort] = useState(() => getArchiveDefaultSort("companies"));
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [confirming, setConfirming] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const entity = archiveEntities.find((item) => item.key === entityKey) || archiveEntities[0];
  const rows = state.data?.items || [];

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    if (currentRole !== "Admin") {
      return undefined;
    }

    let active = true;
    setState((current) => ({ ...current, error: "", loading: true }));

    entity
      .list({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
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

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [currentRole, deferredQuery, entity, page, pageSize, sort]);

  async function reloadArchive(targetPage = page) {
    const data = await entity.list({
      page: targetPage,
      pageSize,
      search: deferredQuery.trim() || null,
      ...getSortParams(sort),
    });
    setState({ data, error: "", loading: false });
    return data;
  }

  function changeArchiveEntity(nextEntityKey) {
    if (nextEntityKey === entityKey) {
      return;
    }

    setEntityKey(nextEntityKey);
    setPage(1);
    setSort(getArchiveDefaultSort(nextEntityKey));
  }

  async function confirmArchiveAction() {
    if (!confirming || submitting) {
      return;
    }

    setSubmitting(true);
    try {
      if (confirming.type === "restore") {
        await entity.restore(confirming.item.id);
        toast.show(entity.key === "employees" ? "Employee reactivated." : "Record restored.");
      } else {
        await entity.hardDelete(confirming.item.id);
        toast.show("Record permanently deleted.");
      }

      setConfirming(null);
      const refreshed = await reloadArchive(page);
      if (!(refreshed.items || []).length && page > 1) {
        setPage(page - 1);
      }
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setSubmitting(false);
    }
  }

  function archiveActions(item) {
    return [
      {
        label: entity.restoreLabel,
        icon: <RefreshCw className="h-3.5 w-3.5" />,
        onSelect: () => setConfirming({ item, type: "restore" }),
      },
      {
        label: "Permanently delete",
        destructive: true,
        icon: <Trash2 className="h-3.5 w-3.5 text-red-400" />,
        onSelect: () => setConfirming({ item, type: "hard" }),
      },
    ];
  }

  function renderArchiveRow(item) {
    if (entity.key === "companies") {
      return (
        <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
          <TableCell className="px-3 py-3 font-medium text-white">{item.name}</TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{formatCompanyIndustry(item)}</TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{formatDate(item.createdAt)}</TableCell>
          <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
        </TableRow>
      );
    }

    if (entity.key === "contacts") {
      return (
        <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
          <TableCell className="px-3 py-3">
            <div className="space-y-0.5">
              <p className="font-medium text-white">{item.name}</p>
              <p className="text-sm text-slate-400">{item.email}</p>
            </div>
          </TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.companyName}</TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.lastContactedOn ? formatDate(item.lastContactedOn) : "—"}</TableCell>
          <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
        </TableRow>
      );
    }

    if (entity.key === "employees") {
      return (
        <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
          <TableCell className="px-3 py-3">
            <div className="space-y-0.5">
              <p className="font-medium text-white">{item.name}</p>
              <p className="text-sm text-slate-400">{item.email}</p>
            </div>
          </TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{formatRole(normalizeRole(item.role))}</TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.managerName || "—"}</TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.currentProductName || "—"}</TableCell>
          <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
        </TableRow>
      );
    }

    if (entity.key === "leads") {
      return (
        <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
          <TableCell className="px-3 py-3">
            <div className="space-y-0.5">
              <p className="font-medium text-white">{item.contactName}</p>
              <p className="text-sm text-slate-400">{item.contactEmail}</p>
            </div>
          </TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.companyName}</TableCell>
          <TableCell className="px-3 py-3"><StatusBadge status={item.status} /></TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{formatDate(item.createdAt)}</TableCell>
          <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
        </TableRow>
      );
    }

    if (entity.key === "orders") {
      return (
        <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
          <TableCell className="px-3 py-3">
            <div className="flex items-center gap-2">
              <span className="font-medium text-white">#{item.id}</span>
              {item.isLocked ? <StatusPill tone="accent">Locked</StatusPill> : null}
            </div>
          </TableCell>
          <TableCell className="px-3 py-3">
            <div className="space-y-0.5">
              <p className="font-medium text-white">{item.leadName}</p>
              <p className="text-sm text-slate-400">{item.leadEmail}</p>
            </div>
          </TableCell>
          <TableCell className="px-3 py-3 text-slate-400">{item.salesRepName}</TableCell>
          <TableCell className="px-3 py-3 text-white">{formatMoneyFixed(item.totalAmount)}</TableCell>
          <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
        </TableRow>
      );
    }

    return (
      <TableRow key={item.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
        <TableCell className="px-3 py-3">
          <div className="space-y-0.5">
            <p className="font-medium text-white">{item.name}</p>
            <p className="max-w-xl truncate text-sm text-slate-400">{item.description || "No description"}</p>
          </div>
        </TableCell>
        <TableCell className="px-3 py-3 text-white">{formatMoney(item.price)}</TableCell>
        <TableCell className="px-3 py-3 text-slate-400">{formatDate(item.createdAt)}</TableCell>
        <TableCell className="px-3 py-3"><RowActionMenu items={archiveActions(item)} /></TableCell>
      </TableRow>
    );
  }

  if (currentRole !== "Admin") {
    return <Navigate to="/dashboard" replace />;
  }

  const confirmingTitle = confirming ? getArchiveRecordTitle(entity.key, confirming.item) : "";
  const confirmationIsHardDelete = confirming?.type === "hard";

  return (
    <Page
      title="Archive"
      description="Restore archived records or permanently remove them after review"
    >
      {state.error ? (
        <EmptyState title="Archive unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Archived records", description: "Soft-deleted and inactive data", icon: ArchiveRestore },
              { label: "Restore scope", description: "Record only, not full cascades", icon: RefreshCw },
              { label: "Permanent delete", description: "Irreversible graph cleanup", icon: ShieldAlert },
            ]}
          />
          <TableCard
            title={`${entity.label} archive`}
            description="Review soft-deleted records before restore or permanent cleanup."
            className="w-full max-w-[1280px] border-white/8 shadow-none"
            action={
              <div className="flex w-full flex-col gap-2 sm:w-auto sm:flex-row sm:items-center">
                <SelectField
                  className="h-8 w-full text-xs sm:w-[190px]"
                  value={entity.key}
                  onChange={(event) => changeArchiveEntity(event.target.value)}
                >
                  {archiveEntities.map((item) => (
                    <option key={item.key} value={item.key}>
                      {item.label}
                    </option>
                  ))}
                </SelectField>
                <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[260px]">
                  <InputGroupAddon>
                    <Search className="h-3.5 w-3.5" />
                  </InputGroupAddon>
                  <InputGroupInput
                    className="h-8 text-xs text-white placeholder:text-slate-500"
                    placeholder={`Search ${entity.label.toLowerCase()}`}
                    value={query}
                    onChange={(event) => setQuery(event.target.value)}
                  />
                </InputGroup>
              </div>
            }
          >
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              {rows.length ? (
                <div className="space-y-2 sm:hidden">
                  {rows.map((item) => (
                    <Card key={item.id} size="sm">
                      <CardContent className="space-y-2 px-2.5 py-2.5">
                        <div className="flex items-start justify-between gap-2">
                          <div className="min-w-0">
                            <p className="truncate text-xs font-medium text-white">
                              {getArchiveRecordTitle(entity.key, item)}
                            </p>
                            <p className="truncate text-[10px] text-slate-400">
                              {getArchiveRecordMeta(entity.key, item).filter(Boolean).join(" · ")}
                            </p>
                          </div>
                          <RowActionMenu items={archiveActions(item)} />
                        </div>
                      </CardContent>
                    </Card>
                  ))}
                </div>
              ) : (
                <p className="py-6 text-center text-xs text-slate-400 sm:hidden">
                  No archived {entity.label.toLowerCase()} returned.
                </p>
              )}
              <div className="hidden sm:block">
                <RowTable
                  columns={getArchiveTableColumns(entity.key, sort, setSort, setPage)}
                  emptyMessage={`No archived ${entity.label.toLowerCase()} returned.`}
                  rows={rows.map(renderArchiveRow)}
                />
              </div>
              <Pager
                page={page}
                pageSize={pageSize}
                setPage={setPage}
                setPageSize={setPageSize}
                totalPages={state.data?.totalPages || 1}
              />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog open={Boolean(confirming)} onOpenChange={(open) => !open && setConfirming(null)}>
        <DialogContent className="w-[min(94vw,560px)]">
          {confirming ? (
            <>
              <DialogHeader>
                <DialogDescription>Archive action</DialogDescription>
                <DialogTitle>
                  {confirmationIsHardDelete
                    ? `Permanently delete ${confirmingTitle}?`
                    : `${entity.restoreLabel} ${confirmingTitle}?`}
                </DialogTitle>
                <DialogDescription>
                  {confirmationIsHardDelete
                    ? "This is an irreversible administrative cleanup operation."
                    : "This reintroduces the selected record to active views where backend rules allow it."}
                </DialogDescription>
              </DialogHeader>
              <Alert
                className={cn(
                  confirmationIsHardDelete
                    ? "border-red-400/25 bg-red-500/10 text-red-50"
                    : "border-amber-300/25 bg-amber-400/10 text-amber-50"
                )}
              >
                {confirmationIsHardDelete ? <ShieldAlert className="h-4 w-4" /> : <RefreshCw className="h-4 w-4" />}
                <AlertTitle>
                  {confirmationIsHardDelete ? "Permanent deletion cannot be undone" : "Restore does not rebuild cascades"}
                </AlertTitle>
                <AlertDescription>
                  {confirmationIsHardDelete
                    ? getArchiveHardDeleteImpact(entity.key)
                    : getArchiveRestoreImpact(entity.key)}
                </AlertDescription>
              </Alert>
              <DialogFooter>
                <Button variant="ghost" type="button" onClick={() => setConfirming(null)}>
                  Cancel
                </Button>
                <Button
                  className={confirmationIsHardDelete ? "bg-red-500 text-white hover:bg-red-400" : ""}
                  disabled={submitting}
                  type="button"
                  variant={confirmationIsHardDelete ? "destructive" : "default"}
                  onClick={confirmArchiveAction}
                >
                  {submitting
                    ? "Working..."
                    : confirmationIsHardDelete
                      ? "Permanently delete"
                      : entity.restoreLabel}
                </Button>
              </DialogFooter>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
    </Page>
  );
}

function AutomationPage({ api }) {
  const [state, setState] = useState({ data: [], error: "", loading: true });
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, error: "", loading: true }));

    api
      .getAutomationJobs()
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data: data || [], error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api]);

  useEffect(() => {
    const interval = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(interval);
  }, []);

  const jobs = state.data || [];
  const registeredJobCount = jobs.filter((job) => job.hangfireRegistered).length;
  const isUsingLiveHangfire = jobs.length > 0 && registeredJobCount === jobs.length;
  const nextJob = jobs
    .map((job) => ({ ...job, remainingMs: getAutomationRemainingMs(job, now) }))
    .sort((first, second) => first.remainingMs - second.remainingMs)[0];

  return (
    <Page
      className="w-full max-w-[1280px]"
      title="Automation monitor"
      description="Recurring jobs, next execution windows, and the data each automation updates"
    >
      {state.error ? (
        <EmptyState title="Automation unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <Card className="overflow-hidden border-white/10 bg-[linear-gradient(135deg,rgba(18,86,215,0.16),transparent_38%),var(--panel)] shadow-xl">
            <CardContent className="grid gap-3 px-3 py-3 md:grid-cols-[1.15fr_0.85fr] md:px-4 md:py-4">
              <div className="min-w-0 space-y-2">
                <div className="flex items-center gap-2">
                  <Badge variant="secondary" className="border-sky-300/20 bg-sky-400/10 text-sky-100">
                    Hangfire Orchestrator
                  </Badge>
                  <Badge
                    variant="outline"
                    className={cn(
                      "border-white/10 bg-white/5 text-[10px]",
                      isUsingLiveHangfire ? "text-emerald-100" : "text-amber-100"
                    )}
                  >
                    {isUsingLiveHangfire ? "Live schedule" : "Configured schedule"}
                  </Badge>
                  <span className="text-xs text-[var(--muted-foreground)]">
                    {registeredJobCount}/{jobs.length || 0} jobs confirmed
                  </span>
                </div>
                <div>
                  <p className="text-sm font-medium text-white sm:text-base">
                    Live countdowns are driven by backend recurring job metadata.
                  </p>
                  <p className="mt-1 max-w-3xl text-xs leading-5 text-[var(--muted-foreground)] sm:text-sm">
                    The API reads Hangfire recurring jobs when Redis is available and falls back to the version-controlled schedule in `RecurringJobRegistrar`.
                  </p>
                </div>
              </div>
              <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] px-3 py-3">
                <div className="flex items-center gap-2">
                  <div className="flex h-7 w-7 items-center justify-center rounded-full border border-sky-300/20 bg-sky-400/10 text-sky-100">
                    <Clock3 className="h-3.5 w-3.5" />
                  </div>
                  <p className="text-[10px] font-semibold uppercase tracking-[0.22em] text-slate-400">Next automation</p>
                </div>
                {nextJob ? (
                  <div className="mt-2 flex items-end justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-white">{nextJob.title}</p>
                      <p className="truncate text-xs text-slate-400">{nextJob.kind}</p>
                    </div>
                    <p className="font-mono text-lg font-semibold text-sky-100 sm:text-2xl">
                      {formatCountdown(nextJob.remainingMs)}
                    </p>
                  </div>
                ) : (
                  <p className="mt-2 text-sm text-slate-400">Loading schedule...</p>
                )}
              </div>
            </CardContent>
          </Card>

          <DataShell
            loading={state.loading}
            skeleton={
              <div className="grid gap-3 lg:grid-cols-3">
                {Array.from({ length: 6 }).map((_, index) => (
                  <Skeleton key={index} className="h-44" />
                ))}
              </div>
            }
          >
            <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
              {jobs.map((job) => {
                const Icon = getAutomationIcon(job);
                const remainingMs = getAutomationRemainingMs(job, now);
                const progress = getAutomationProgress(job, now);

                return (
                  <Card key={job.id} className="border-white/10 bg-[var(--panel)] shadow-xl" size="sm">
                    <CardHeader className="px-3 pb-0 md:px-4">
                      <div className="flex items-start justify-between gap-3">
                        <div className="flex min-w-0 gap-3">
                          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border border-sky-300/20 bg-sky-400/10 text-sky-100">
                            <Icon className="h-4 w-4" />
                          </div>
                          <div className="min-w-0">
                            <CardTitle className="truncate text-sm text-white">{job.title}</CardTitle>
                            <CardDescription className="truncate text-xs">{job.kind}</CardDescription>
                          </div>
                        </div>
                        <Badge variant="outline" className="shrink-0 border-white/10 bg-white/5 text-[10px] text-slate-300">
                          {job.cadence}
                        </Badge>
                      </div>
                    </CardHeader>
                    <CardContent className="space-y-3 px-3 py-3 md:px-4">
                      <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] px-3 py-2.5">
                        <div className="flex items-end justify-between gap-3">
                          <div className="flex min-w-0 items-center gap-2">
                            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full border border-sky-300/20 bg-sky-400/10 text-sky-100">
                              <Clock3 className="h-4 w-4" />
                            </div>
                            <div className="min-w-0">
                              <p className="text-[10px] uppercase tracking-[0.18em] text-slate-500">Next run in</p>
                              <p className="mt-1 font-mono text-xl font-semibold text-white">
                                {formatCountdown(remainingMs)}
                              </p>
                            </div>
                          </div>
                          <p className="text-right text-xs text-slate-400">{job.lastState || "Pending"}</p>
                        </div>
                        <Progress value={progress} className="mt-2 h-1.5" />
                      </div>
                      <p className="min-h-10 text-xs leading-5 text-[var(--muted-foreground)]">{job.description}</p>
                      <Separator className="bg-white/10" />
                      <div className="grid grid-cols-2 gap-2 text-xs">
                        <div className="min-w-0">
                          <p className="text-slate-500">Touches</p>
                          <p className="truncate text-slate-300">{job.touches}</p>
                        </div>
                        <div className="min-w-0 text-right">
                          <p className="text-slate-500">Last state</p>
                          <p className="truncate text-slate-300">{job.lastState || "Pending"}</p>
                        </div>
                      </div>
                    </CardContent>
                  </Card>
                );
              })}
            </div>
          </DataShell>
        </div>
      )}
    </Page>
  );
}

function getAutomationIcon(job) {
  if (job.id?.includes("no-call")) {
    return PhoneOff;
  }

  if (job.id?.includes("lead")) {
    return ClipboardList;
  }

  if (job.id?.includes("report")) {
    return Download;
  }

  if (job.id?.includes("reviewer")) {
    return Users;
  }

  if (job.id?.includes("leaderboard") || job.id?.includes("summary")) {
    return BarChart3;
  }

  return RefreshCw;
}

function getAutomationRemainingMs(job, now) {
  const nextTime = getEffectiveAutomationNextTime(job, now);
  if (!Number.isFinite(nextTime)) {
    return 0;
  }

  return Math.max(0, nextTime - now);
}

function getEffectiveAutomationNextTime(job, now) {
  const configuredNext = new Date(job.nextExecutionUtc).getTime();
  if (!Number.isFinite(configuredNext)) {
    return Number.NaN;
  }

  if (configuredNext > now) {
    return configuredNext;
  }

  if (job.cron?.startsWith("*/5")) {
    const intervalMs = 5 * 60 * 1000;
    const elapsedIntervals = Math.floor((now - configuredNext) / intervalMs) + 1;
    return configuredNext + elapsedIntervals * intervalMs;
  }

  if (job.cron === "0 2 1 * *") {
    const next = new Date(configuredNext);
    while (next.getTime() <= now) {
      next.setUTCMonth(next.getUTCMonth() + 1);
    }
    return next.getTime();
  }

  const dayMs = 24 * 60 * 60 * 1000;
  const elapsedDays = Math.floor((now - configuredNext) / dayMs) + 1;
  return configuredNext + elapsedDays * dayMs;
}

function getAutomationCadenceMs(job, now) {
  if (job.cron?.startsWith("*/5")) {
    return 5 * 60 * 1000;
  }

  if (job.cron === "0 2 1 * *") {
    const next = new Date(getEffectiveAutomationNextTime(job, now));
    const previous = new Date(Date.UTC(next.getUTCFullYear(), next.getUTCMonth() - 1, 1, 2, 0, 0));
    return Math.max(1, next.getTime() - previous.getTime());
  }

  return 24 * 60 * 60 * 1000;
}

function getAutomationProgress(job, now) {
  const cadenceMs = getAutomationCadenceMs(job, now);
  const remainingMs = getAutomationRemainingMs(job, now);
  return Math.max(0, Math.min(100, 100 - (remainingMs / cadenceMs) * 100));
}

function formatCountdown(ms) {
  if (ms <= 0) {
    return "00:00:00";
  }

  const totalSeconds = Math.floor(ms / 1000);
  const days = Math.floor(totalSeconds / 86400);
  const hours = Math.floor((totalSeconds % 86400) / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  const time = [hours, minutes, seconds].map((part) => String(part).padStart(2, "0")).join(":");

  return days ? `${days}d ${time}` : time;
}

function isRestrictedDownloadWebView() {
  const userAgent = navigator.userAgent || "";

  return /Instagram|FBAN|FBAV|FB_IAB|Line\/|LinkedInApp|Twitter|wv\)/i.test(userAgent);
}

async function downloadActivityReportFile(api, reportId, options = {}) {
  if (!options.forceDownload && isRestrictedDownloadWebView()) {
    return {
      type: "blocked",
    };
  }

  const { blob, fileName } = await api.downloadActivityReport(reportId);
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.rel = "noopener";
  document.body.appendChild(link);
  link.click();
  link.remove();

  window.setTimeout(() => URL.revokeObjectURL(url), 60000);
  return { fileName, type: "download" };
}

function ReportActionButton({ downloading, onDownload, onRefresh, report }) {
  const completed = formatReportStatus(report.status) === "Completed";

  if (completed) {
    return (
      <Button
        aria-label="Download report"
        disabled={downloading}
        size="icon-sm"
        type="button"
        variant="secondary"
        onClick={onDownload}
      >
        <Download className="h-4 w-4" />
      </Button>
    );
  }

  return (
    <Button
      aria-label="Refresh report status"
      size="icon-sm"
      type="button"
      variant="ghost"
      onClick={onRefresh}
    >
      <RefreshCw className="h-4 w-4" />
    </Button>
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
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [sort, setSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [reportEmployee, setReportEmployee] = useState(null);
  const [modal, setModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [downloadBlocked, setDownloadBlocked] = useState(false);
  const [downloadingReportId, setDownloadingReportId] = useState(null);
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
    const data = await api.getActivityReports({
      page: currentPage,
      pageSize,
      ...getSortParams(sort),
    });
    setState({ data, error: "", loading: false });
  }

  async function handleReportDownload(reportId, options = {}) {
    setDownloadingReportId(reportId);
    try {
      const result = await downloadActivityReportFile(api, reportId, options);
      if (result.type === "blocked") {
        setDownloadBlocked(true);
      }
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDownloadingReportId(null);
    }
  }

  async function refreshActivityReport(reportId) {
    try {
      const latest = await api.getActivityReport(reportId);
      setState((current) => ({
        ...current,
        data: {
          ...current.data,
          items: current.data.items.map((item) =>
            item.reportId === reportId ? { ...item, ...latest } : item
          ),
        },
      }));
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    }
  }

  useEffect(() => {
    let active = true;
    setState({ data: null, error: "", loading: true });

    api
      .getActivityReports({ page, pageSize, ...getSortParams(sort) })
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
  }, [api, page, pageSize, sort]);

  return (
    <Page
      title="Activity reports"
      description="Queue, monitor, and download reports"
      action={
        <div className="flex flex-col gap-2 md:flex-row md:items-end">
          <Button className="h-8 px-3 text-[11px] sm:h-9 sm:px-4" onClick={() => setModal(true)}>
            <Plus className="h-4 w-4" />
            Request activity report
          </Button>
        </div>
      }
    >
      {state.error ? (
        <EmptyState title="Reports unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Queue", description: "Monitor report status", icon: ClipboardList },
              { label: "Exports", description: "Download completed files", icon: Download },
              { label: "Scope", description: "Generated per employee", icon: Users },
            ]}
          />
          <TableCard
            title="Requested reports"
            className="w-full max-w-[1280px] border-white/8 shadow-none"
          >
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
            <div className="space-y-2 sm:hidden">
              {(state.data?.items || []).map((report) => (
                <Card key={report.reportId} size="sm">
                  <CardContent className="space-y-1 px-2 py-2">
                    <div className="flex items-start justify-between gap-2">
                      <div className="min-w-0">
                        <p className="truncate text-[11px] font-medium text-white">
                          {report.employeeName || `Employee #${report.employeeId}`}
                        </p>
                        <p className="text-[9px] text-slate-400">
                          {formatDate(report.startDate)} - {formatDate(report.endDate)}
                        </p>
                      </div>
                      <StatusPill tone={reportBadgeVariant(report.status)}>
                        {formatReportStatus(report.status)}
                      </StatusPill>
                    </div>
                    <p className="text-[9px] text-slate-400">
                      {formatDate(report.createdAt)} · {report.completedAt ? formatDate(report.completedAt) : "Pending"}
                    </p>
                    <div className="flex justify-end">
                      <ReportActionButton
                        downloading={downloadingReportId === report.reportId}
                        onDownload={() => handleReportDownload(report.reportId)}
                        onRefresh={() => refreshActivityReport(report.reportId)}
                        report={report}
                      />
                    </div>
                  </CardContent>
                </Card>
              ))}
            </div>
            <div className="hidden sm:block">
              <RowTable
                columns={[
                  "Employee",
                  "Range",
                  sortableColumn("Status", "Status", sort, setSort, setPage),
                  sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                  sortableColumn("Completed", "CompletedAt", sort, setSort, setPage, "desc"),
                  "Actions",
                ]}
                rows={(state.data?.items || []).map((report) => (
                  <TableRow key={report.reportId} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                    <TableCell className="px-3 py-3 text-white">
                      {report.employeeName || `Employee #${report.employeeId}`}
                    </TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">
                      {formatDate(report.startDate)} – {formatDate(report.endDate)}
                    </TableCell>
                    <TableCell className="px-3 py-3">
                      <StatusPill tone={reportBadgeVariant(report.status)}>
                        {formatReportStatus(report.status)}
                      </StatusPill>
                    </TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">{formatDate(report.createdAt)}</TableCell>
                    <TableCell className="px-3 py-3 text-slate-400">
                      {report.completedAt ? formatDate(report.completedAt) : "—"}
                    </TableCell>
                    <TableCell className="px-3 py-3">
                      <ReportActionButton
                        downloading={downloadingReportId === report.reportId}
                        onDownload={() => handleReportDownload(report.reportId)}
                        onRefresh={() => refreshActivityReport(report.reportId)}
                        report={report}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              />
            </div>
            <Pager
              page={page}
              pageSize={pageSize}
              setPage={setPage}
              setPageSize={setPageSize}
              totalPages={state.data?.totalPages || 1}
            />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog open={modal} onOpenChange={setModal}>
        <DialogContent className="w-[min(94vw,560px)]">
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
              <DatePickerField defaultValue={todayInputValue()} name="startDate" required />
            </Field>
            <Field label="End date">
              <DatePickerField defaultValue={todayInputValue()} name="endDate" required />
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
      <Dialog open={downloadBlocked} onOpenChange={setDownloadBlocked}>
        <DialogContent className="w-[min(94vw,520px)]">
          <DialogHeader>
            <DialogTitle>Download blocked by embedded browser</DialogTitle>
            <DialogDescription>
              Instagram and similar in-app browsers block file downloads. Open the demo in Chrome, Firefox, or Safari, sign in again if needed, and download the report there.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button
              type="button"
              variant="ghost"
              onClick={() => {
                if (!navigator.clipboard) {
                  toast.show("Clipboard access is not available in this browser.", "danger");
                  return;
                }

                navigator.clipboard
                  .writeText(window.location.origin)
                  .then(() => toast.show("Demo link copied."))
                  .catch((error) => toast.show(error instanceof Error ? error.message : String(error), "danger"));
              }}
            >
              Copy demo link
            </Button>
            <Button type="button" onClick={() => setDownloadBlocked(false)}>
              Got it
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </Page>
  );
}

function truncateChartLabel(value, maxLength = 18) {
  const label = String(value ?? "");
  return label.length > maxLength ? `${label.slice(0, maxLength - 1)}...` : label;
}

function DashboardCurrentScopeCard({
  commissionProgress,
  dueToday,
  focusName,
  isManagerScope,
  metrics,
  placeholder = false,
}) {
  return (
    <Card className="min-w-0 border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl">
      <CardHeader className="px-3 pb-0 md:px-4">
        <div className="flex items-start justify-between gap-2">
          <div className="min-w-0 space-y-1">
            <div className="flex items-center gap-1.5">
              <CardTitle className="text-sm text-white sm:text-base">Current scope</CardTitle>
            </div>
            <CardDescription className="truncate text-slate-400">
              {placeholder ? "No employee selected" : focusName}
            </CardDescription>
          </div>
        </div>
      </CardHeader>
      <CardContent className="min-w-0 space-y-3 px-3 py-3 md:px-4 md:py-4">
        {placeholder ? (
          <div className="flex min-h-[260px] items-center rounded-xl border border-white/10 bg-[var(--panel-soft)] p-5">
            <p className="text-balance text-lg font-medium leading-7 text-slate-300/80">
              Select an employee to view scope-specific earnings, lead ownership, and follow-up activity.
            </p>
          </div>
        ) : (
          <>
            <ScopeMetricsCard items={metrics} />
            <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] p-3">
              <div className="flex items-center justify-between gap-3">
                <p className="text-[10px] uppercase tracking-[0.14em] text-slate-500">
                  Commission progress
                </p>
                <span className="text-xs text-slate-400">
                  {commissionProgress.nextRatePercent
                    ? `Next tier ${formatPercent(commissionProgress.nextRatePercent)}`
                    : "Top tier reached"}
                </span>
              </div>
              <Progress
                value={commissionProgress.progressPercent}
                className="mt-3 h-2 bg-[rgba(26,105,255,0.16)] [&_[data-slot=progress-indicator]]:bg-[linear-gradient(90deg,#1a69ff,#3bb3ff)]"
              />
              <p className="mt-3 text-xs text-slate-400">
                {commissionProgress.nextThreshold
                  ? `${formatMoney(commissionProgress.remainingRevenue)} to reach ${formatPercent(commissionProgress.nextRatePercent)}`
                  : `Current rate ${formatPercent(commissionProgress.currentRatePercent)} is the highest available tier.`}
              </p>
            </div>
            {!isManagerScope && dueToday.length ? (
              <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] p-3">
                <p className="text-[10px] uppercase tracking-[0.14em] text-slate-500">Due today</p>
                <div className="mt-2 flex flex-col gap-2">
                  {dueToday.map((item) => (
                    <div key={item.id} className="flex items-start justify-between gap-3">
                      <div className="min-w-0">
                        <p className="truncate text-sm font-medium text-white">{item.contactName}</p>
                        <p className="truncate text-xs text-slate-400">
                          {item.companyName} · {formatDateTime(item.dueAt)}
                        </p>
                      </div>
                      <StatusPill tone={item.isOverdue ? "danger" : "accent"}>
                        {item.isOverdue ? "Overdue" : "Today"}
                      </StatusPill>
                    </div>
                  ))}
                </div>
              </div>
            ) : (
              <p className="text-sm text-slate-400">
                No due-today items returned for the current focus.
              </p>
            )}
          </>
        )}
      </CardContent>
    </Card>
  );
}

function LeadTrendCard({ leadTrendPage, rows, setLeadTrendPage, tooltip }) {
  const pageSize = 10;
  const sortedRows = [...rows].sort((left, right) => new Date(right.date || 0) - new Date(left.date || 0));
  const visibleRows = sortedRows.slice((leadTrendPage - 1) * pageSize, leadTrendPage * pageSize);
  const chartRows = [...visibleRows].reverse().map((row) => ({
    count: Number(row.count || 0),
    date: formatDate(row.date),
  }));
  const chartConfig = {
    count: {
      label: "Logged leads",
      color: "#3bb3ff",
    },
  };

  return (
    <TableCard title="Lead trend" tooltip={tooltip}>
      <div className="sm:hidden">
        <div className="overflow-hidden rounded-xl border border-white/10 bg-[var(--panel-soft)]">
          {visibleRows.map((row, index) => (
            <div
              key={`${row.date}-${row.count}`}
              className={cn(
                "grid grid-cols-[minmax(0,1fr)_auto] items-center gap-3 px-3 py-2.5 text-xs",
                index % 2 === 0 ? "bg-[var(--panel-soft)]" : "bg-[var(--panel-soft-strong)]"
              )}
            >
              <p className="truncate text-sm font-medium text-white">{formatDate(row.date)}</p>
              <p className="shrink-0 text-sm text-slate-300">
                <AnimatedStatValue value={row.count} />
              </p>
            </div>
          ))}
        </div>
      </div>
      <div className="hidden sm:block">
        <RowTable
          columns={["Date", "Count"]}
          rows={visibleRows.map((row) => (
            <TableRow
              key={`${row.date}-${row.count}`}
              className="border-white/10 odd:bg-[var(--panel-soft)] even:bg-[var(--panel-soft-strong)] hover:bg-[var(--panel-soft-strong)]"
            >
              <TableCell className="px-3 py-3 text-white">{formatDate(row.date)}</TableCell>
              <TableCell className="px-3 py-3 text-slate-400">
                <AnimatedStatValue value={row.count} />
              </TableCell>
            </TableRow>
          ))}
        />
      </div>
      {visibleRows.length ? (
        <>
          <Separator className="bg-white/8" />
          <ChartContainer
            config={chartConfig}
            className="aspect-auto h-[180px] w-full min-w-0 [&_.recharts-cartesian-axis-tick_text]:fill-slate-400"
          >
            <AreaChart data={chartRows} margin={{ left: 0, right: 10, top: 12, bottom: 0 }}>
              <defs>
                <linearGradient id="leadTrendFill" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="#3bb3ff" stopOpacity={0.38} />
                  <stop offset="55%" stopColor="#1a69ff" stopOpacity={0.14} />
                  <stop offset="100%" stopColor="#1a69ff" stopOpacity={0.02} />
                </linearGradient>
              </defs>
              <CartesianGrid vertical={false} stroke="rgba(255,255,255,0.08)" />
              <XAxis
                dataKey="date"
                tickLine={false}
                axisLine={false}
                tickMargin={8}
                tick={{ fontSize: 10 }}
              />
              <YAxis hide domain={[0, "dataMax + 1"]} />
              <ChartTooltip
                cursor={{ stroke: "rgba(59,179,255,0.35)", strokeWidth: 1 }}
                content={
                  <ChartTooltipContent
                    className="border-white/10 bg-[var(--panel)] text-white"
                    formatter={(value) => (
                      <div className="flex min-w-28 items-center justify-between gap-3">
                        <span className="text-slate-400">Logged leads</span>
                        <span className="font-mono text-white">{Number(value || 0)}</span>
                      </div>
                    )}
                  />
                }
              />
              <Area
                type="monotone"
                dataKey="count"
                stroke="#3bb3ff"
                strokeWidth={2.5}
                fill="url(#leadTrendFill)"
                fillOpacity={1}
                dot={{ r: 2.5, strokeWidth: 1.5, fill: "#071426", stroke: "#3bb3ff" }}
                activeDot={{ r: 4, strokeWidth: 0, fill: "#7dd3fc" }}
              />
            </AreaChart>
          </ChartContainer>
        </>
      ) : null}
      <Pager
        page={leadTrendPage}
        setPage={setLeadTrendPage}
        totalPages={Math.max(1, Math.ceil((rows.length || 0) / pageSize))}
      />
    </TableCard>
  );
}

function DashboardLeaderboardCard({ rows }) {
  return (
    <DetailSection
      description="Quarterly revenue"
      title="Leaderboard"
      tooltip="Leaderboard values are generated by a recurring background job, so recent order item additions or deletions may not be reflected immediately."
    >
      <LeaderboardList rows={rows} />
    </DetailSection>
  );
}

function RevenueGroupingCard({
  grouping,
  groupingValue,
  options,
  page,
  setPage,
  setGroupingValue,
  tooltip,
}) {
  const hasGroupingChoices = options.length > 1;
  const title = hasGroupingChoices
    ? "Revenue by grouping"
    : `Revenue by ${grouping.label.toLowerCase()}`;
  const description =
    grouping.value === "company"
      ? "Top 10 grossing companies"
      : grouping.value === "product"
        ? "Top 5 grossing products"
        : `Grouped by ${grouping.label.toLowerCase()}`;

  return (
    <Card className="min-w-0 border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl">
      <CardHeader className="px-3 pb-0 md:px-4">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0 space-y-1">
            <div className="flex items-center gap-1.5">
              <CardTitle className="text-sm text-white sm:text-base">{title}</CardTitle>
              <InfoTooltip content={tooltip} />
            </div>
            <CardDescription className="text-slate-400">{description}</CardDescription>
          </div>
          {hasGroupingChoices ? (
            <div className="w-32 shrink-0">
              <SelectField
                className="h-8 text-[10px]"
                value={groupingValue}
                onChange={(event) => setGroupingValue(event.target.value)}
              >
                {options.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </SelectField>
            </div>
          ) : null}
        </div>
      </CardHeader>
      <CardContent className="min-w-0 px-3 py-3 md:px-4 md:py-4">
        <RevenueGroupingChart grouping={grouping} page={page} setPage={setPage} />
      </CardContent>
    </Card>
  );
}

function RevenueGroupingChart({ grouping, page, setPage }) {
  const pageSize = grouping.value === "salesRep" ? 10 : 6;
  const colors = ["#1a69ff", "#3bb3ff", "#42b983", "#f0b45c", "#ee6d5e", "#7dd3fc"];
  const items = grouping.items || [];
  const pagedItems =
    grouping.value === "salesRep"
      ? items.slice((page - 1) * pageSize, page * pageSize)
      : items;
  const chartData = pagedItems.map((item, index) => ({
    chartLabel: grouping.labelFormatter
      ? grouping.labelFormatter(item[grouping.labelKey])
      : String(item[grouping.labelKey] ?? "Unknown"),
    chartRank: `#${index + 1}`,
    chartValue: Number(item[grouping.valueKey] || 0),
    fill: colors[index % colors.length],
  }));
  const chartConfig = {
    primary: { label: grouping.label, color: "#1a69ff" },
    secondary: { label: grouping.label, color: "#3bb3ff" },
  };

  if (!chartData.length) {
    return <p className="text-sm text-[var(--muted-foreground)]">No rows returned.</p>;
  }

  const total = chartData.reduce((sum, item) => sum + item.chartValue, 0);
  const progressDenominator =
    grouping.value === "salesRep" || grouping.value === "company"
      ? Math.max(...chartData.map((item) => item.chartValue), 0)
      : total;
  const showPieChart = !["salesRep", "company"].includes(grouping.value);

  return (
    <div className="space-y-4">
      <div className="grid gap-2">
        {chartData.map((item) => (
          <div key={`${item.chartLabel}-summary`} className="space-y-1.5 rounded-lg border border-white/8 bg-[var(--panel-soft)] px-2.5 py-2.5">
            <div className="flex items-center justify-between gap-3 text-xs">
              <span className="flex min-w-0 items-center gap-2 text-slate-400">
                <span className="h-2.5 w-2.5 shrink-0 rounded-full" style={{ backgroundColor: item.fill }} />
                <span className="truncate">{item.chartLabel}</span>
              </span>
              <span className="shrink-0 font-medium text-white">{formatMoney(item.chartValue)}</span>
            </div>
            <Progress
              value={progressDenominator ? (item.chartValue / progressDenominator) * 100 : 0}
              style={{ "--bar-color": item.fill }}
              className="h-2 bg-[rgba(26,105,255,0.14)] [&_[data-slot=progress-indicator]]:bg-[var(--bar-color)]"
            />
          </div>
        ))}
      </div>
      {grouping.value === "salesRep" ? (
        <Pager
          page={page}
          setPage={setPage}
          totalPages={Math.max(1, Math.ceil((items.length || 0) / pageSize))}
          compact
        />
      ) : null}
      <div className="border-t border-white/8 pt-4">
      {showPieChart ? (
        <ChartContainer config={chartConfig} className="mx-auto h-[240px] w-full max-w-[300px]">
          <PieChart>
            <ChartTooltip
              cursor={false}
              content={
                <ChartTooltipContent
                  className="border-white/10 bg-[var(--panel)] text-white"
                  formatter={(value, name, item) => (
                    <div className="flex min-w-36 items-center justify-between gap-3">
                      <span className="truncate text-slate-400">{item.payload.chartLabel}</span>
                      <span className="font-mono text-white">{formatMoney(Number(value || 0))}</span>
                    </div>
                  )}
                  hideLabel
                />
              }
            />
            <Pie
              data={chartData}
              dataKey="chartValue"
              nameKey="chartLabel"
              innerRadius={62}
              outerRadius={98}
              paddingAngle={2}
              strokeWidth={0}
            >
              {chartData.map((slice) => (
                <Cell key={`${slice.chartLabel}-pie`} fill={slice.fill} />
              ))}
            </Pie>
          </PieChart>
        </ChartContainer>
      ) : (
        <ChartContainer config={chartConfig} className="h-[220px] w-full">
          <AreaChart data={chartData} margin={{ bottom: 0, left: 4, right: 12, top: 12 }}>
            <defs>
              <linearGradient id={`revenueGroupingFill-${grouping.value}`} x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#3bb3ff" stopOpacity={0.34} />
                <stop offset="58%" stopColor="#1a69ff" stopOpacity={0.12} />
                <stop offset="100%" stopColor="#1a69ff" stopOpacity={0.02} />
              </linearGradient>
            </defs>
            <CartesianGrid vertical={false} stroke="rgba(255,255,255,0.08)" />
            <XAxis
              axisLine={false}
              dataKey="chartRank"
              tick={{ fill: "#94a3b8", fontSize: 10 }}
              tickLine={false}
              tickMargin={8}
            />
            <YAxis hide domain={[0, "dataMax"]} />
            <ChartTooltip
              cursor={{ stroke: "rgba(59,179,255,0.35)", strokeWidth: 1 }}
              content={
                <ChartTooltipContent
                  className="border-white/10 bg-[var(--panel)] text-white"
                  formatter={(value, name, item) => (
                    <div className="flex min-w-36 items-center justify-between gap-3">
                      <span className="truncate text-slate-400">{item.payload.chartLabel}</span>
                      <span className="font-mono text-white">{formatMoney(Number(value || 0))}</span>
                    </div>
                  )}
                  hideLabel
                />
              }
            />
            <Area
              dataKey="chartValue"
              fill={`url(#revenueGroupingFill-${grouping.value})`}
              fillOpacity={1}
              stroke="#3bb3ff"
              strokeWidth={2.5}
              type="monotone"
              dot={{ r: 2.5, strokeWidth: 1.5, fill: "#071426", stroke: "#3bb3ff" }}
              activeDot={{ r: 4, strokeWidth: 0, fill: "#7dd3fc" }}
            />
          </AreaChart>
        </ChartContainer>
      )}
      </div>
    </div>
  );
}

function ChartCard({
  className = "",
  description,
  footer,
  items,
  labelKey,
  labelFormatter = (value) => String(value ?? "Unknown"),
  title,
  tooltip,
  valueFormatter = formatMoney,
  valueKey,
}) {
  const chartData = items.map((item, index) => ({
    ...item,
    chartLabel: labelFormatter(item[labelKey]),
    chartValue: Number(item[valueKey] || 0),
    fill: index % 2 === 0 ? "var(--color-primary)" : "var(--color-secondary)",
  }));
  const chartConfig = {
    primary: {
      label: title || "Value",
      color: "#1a69ff",
    },
    secondary: {
      label: title || "Value",
      color: "#3bb3ff",
    },
  };
  const chartHeight = Math.max(190, chartData.length * 34);

  return (
    <Card className={cn("min-w-0 border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl", className)}>
      <CardHeader className="px-4 pb-0">
        <div className="flex items-center gap-1.5">
          <CardTitle className="text-white">{title}</CardTitle>
          {tooltip ? <InfoTooltip content={tooltip} /> : null}
        </div>
        {description ? <CardDescription className="text-slate-400">{description}</CardDescription> : null}
      </CardHeader>
      <CardContent className="min-w-0 space-y-3 px-3 py-3 md:px-4 md:py-4">
        {chartData.length ? (
          <>
            <ChartContainer
              config={chartConfig}
              className="aspect-auto w-full min-w-0 [&_.recharts-cartesian-axis-tick_text]:fill-slate-400"
              style={{ height: chartHeight }}
            >
              <BarChart
                data={chartData}
                layout="vertical"
                margin={{ left: 0, right: 12, top: 4, bottom: 4 }}
              >
                <CartesianGrid horizontal={false} stroke="rgba(255,255,255,0.08)" />
                <XAxis
                  type="number"
                  hide
                />
                <YAxis
                  dataKey="chartLabel"
                  type="category"
                  tickLine={false}
                  axisLine={false}
                  width={92}
                  tickMargin={8}
                  tickFormatter={(value) => truncateChartLabel(value)}
                  tick={{ fontSize: 11 }}
                />
                <ChartTooltip
                  cursor={{ fill: "rgba(255,255,255,0.04)" }}
                  content={
                    <ChartTooltipContent
                      className="border-white/10 bg-[var(--panel)] text-white"
                      formatter={(value, name, item) => (
                        <div className="flex min-w-36 items-center justify-between gap-3">
                          <span className="truncate text-slate-400">{item.payload.chartLabel}</span>
                          <span className="font-mono text-white">{valueFormatter(Number(value || 0))}</span>
                        </div>
                      )}
                      hideLabel
                    />
                  }
                />
                <Bar dataKey="chartValue" radius={[0, 6, 6, 0]} barSize={14}>
                  {chartData.map((entry) => (
                    <Cell key={`${entry.chartLabel}-${entry.chartValue}`} fill={entry.fill} />
                  ))}
                </Bar>
              </BarChart>
            </ChartContainer>
            <div className="grid gap-1.5">
              {chartData.slice(0, 4).map((item) => (
                <div key={`${item.chartLabel}-summary`} className="flex items-center justify-between gap-3 text-xs">
                  <span className="min-w-0 truncate text-slate-400">{item.chartLabel}</span>
                  <span className="shrink-0 font-medium text-white">{valueFormatter(item.chartValue)}</span>
                </div>
              ))}
            </div>
            {footer}
          </>
        ) : (
          <p className="text-sm text-[var(--muted-foreground)]">No rows returned.</p>
        )}
      </CardContent>
    </Card>
  );
}

function LeaderboardList({ rows }) {
  if (!rows.length) {
    return <p className="text-sm text-slate-400">No leaderboard rows returned.</p>;
  }

  const visibleRows = rows.slice(0, 10);

  return (
    <div className="overflow-hidden rounded-xl border border-white/10 bg-[var(--panel-soft)]">
      <div className="divide-y divide-white/8">
        {visibleRows.map((entry) => {
          const rankStyle = getLeaderboardRankStyle(entry.rank);

          return (
              <div key={`${entry.rank}-${entry.employeeName}`} className={cn("grid grid-cols-[48px_minmax(0,1fr)_auto] items-center gap-3 px-3 py-3.5", rankStyle.row)}>
                <Badge variant="outline" className={cn("justify-center rounded-full px-2 text-[10px]", rankStyle.badge)}>
                    #{entry.rank}
                  </Badge>
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium text-white">{entry.employeeName}</p>
                  <p className="truncate text-[11px] text-slate-400">
                    {entry.managerName ? `Managed by ${entry.managerName}` : "Top performer"}
                  </p>
                </div>
                <span className="text-right text-xs font-semibold text-white sm:text-sm">
                  <AnimatedStatValue value={formatMoneyFixed(entry.revenue)} />
                </span>
              </div>
          );
        })}
      </div>
    </div>
  );
}

function ScopeMetricsCard({ items }) {
  return (
    <Card className="overflow-hidden border-white/10 bg-[var(--panel-soft)]" size="sm">
      <CardContent className="p-0">
        <div className="divide-y divide-white/8">
          {items.map((item) => (
            <div key={item.label} className="flex min-w-0 items-center justify-between gap-3 px-3 py-2.5">
              <p className="truncate text-[10px] uppercase tracking-[0.14em] text-slate-500">{item.label}</p>
              <p className="shrink-0 truncate text-sm font-semibold text-white sm:text-base">
                <AnimatedStatValue value={item.value} />
              </p>
            </div>
          ))}
        </div>
      </CardContent>
    </Card>
  );
}

function PieChartCard({ items, labelKey, title, tooltip, valueKey }) {
  const colors = ["#1a69ff", "#3bb3ff", "#42b983", "#f0b45c", "#ee6d5e", "#7dd3fc"];
  const chartConfig = {
    value: {
      label: title,
      color: "#1a69ff",
    },
  };
  const chartData = items.map((item, index) => {
    const value = Number(item[valueKey] || 0);
    const rawLabel = item[labelKey];
    const label =
      labelKey === "industry" || String(labelKey).toLowerCase().includes("industry")
        ? formatIndustry(rawLabel)
        : rawLabel;

    return {
      color: colors[index % colors.length],
      label,
      value,
    };
  });

  return (
    <Card className="min-w-0 border-white/10 bg-[var(--panel)] shadow-xl backdrop-blur-xl">
      <CardHeader className="px-4 pb-0">
        <div className="flex items-center gap-1.5">
          <CardTitle className="text-white">{title}</CardTitle>
          {tooltip ? <InfoTooltip content={tooltip} /> : null}
        </div>
      </CardHeader>
      <CardContent className="min-w-0 space-y-3 px-3 py-3 md:px-4 md:py-4">
        {chartData.length ? (
          <>
            <ChartContainer config={chartConfig} className="mx-auto h-[180px] w-full max-w-[280px]">
              <PieChart>
                <ChartTooltip
                  cursor={false}
                  content={
                    <ChartTooltipContent
                      className="border-white/10 bg-[var(--panel)] text-white"
                      formatter={(value, name, item) => (
                        <div className="flex min-w-36 items-center justify-between gap-3">
                          <span className="truncate text-slate-400">{item.payload.label}</span>
                          <span className="font-mono text-white">{formatMoney(Number(value || 0))}</span>
                        </div>
                      )}
                      hideLabel
                    />
                  }
                />
                <Pie
                  data={chartData}
                  dataKey="value"
                  nameKey="label"
                  innerRadius={48}
                  outerRadius={76}
                  paddingAngle={2}
                  strokeWidth={0}
                >
                  {chartData.map((slice) => (
                    <Cell key={slice.label} fill={slice.color} />
                  ))}
                </Pie>
              </PieChart>
            </ChartContainer>
            <div className="min-w-0 space-y-2">
              {chartData.map((slice) => (
                <div
                  key={slice.label}
                  className="flex min-w-0 items-center justify-between gap-3 rounded-lg border border-white/8 bg-[var(--panel-soft)] px-3 py-2"
                >
                  <div className="flex min-w-0 items-center gap-2.5">
                    <span className="h-2.5 w-2.5 rounded-full" style={{ backgroundColor: slice.color }} />
                    <span className="truncate text-xs font-medium text-white sm:text-sm">{slice.label}</span>
                  </div>
                  <div className="shrink-0 text-xs text-[var(--muted-foreground)] sm:text-sm">
                    {formatMoney(slice.value)}
                  </div>
                </div>
              ))}
            </div>
          </>
        ) : (
          <p className="text-sm text-[var(--muted-foreground)]">No rows returned.</p>
        )}
      </CardContent>
    </Card>
  );
}

function Metric({ compact = false, label, value }) {
  return (
    <div className="rounded-lg border border-white/10 bg-[var(--panel-soft)] p-2 sm:rounded-xl sm:p-3">
      <p className="text-[9px] uppercase tracking-[0.12em] text-slate-500 sm:text-[11px] sm:tracking-[0.16em]">{label}</p>
      <p
        className={
          compact
            ? "mt-1 truncate text-sm font-medium text-white sm:mt-1.5 sm:text-sm"
            : "mt-1 text-sm font-semibold text-white sm:mt-1.5 sm:text-xl"
        }
      >
        {value}
      </p>
    </div>
  );
}

function Field({ children, className, label }) {
  return (
    <UiField className={className}>
      <FieldLabel className="text-slate-200">{label}</FieldLabel>
      <FieldContent>{children}</FieldContent>
    </UiField>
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
