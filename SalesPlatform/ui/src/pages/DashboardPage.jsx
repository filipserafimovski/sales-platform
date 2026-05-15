import {
  BriefcaseBusiness,
  Building2,
  ClipboardList,
  PhoneOff,
  ShoppingCart,
} from "lucide-react";
import {
  useEffect,
  useState,
} from "react";
import { useNavigate } from "react-router-dom";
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
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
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
import { Progress } from "@/components/ui/progress";
import { Separator } from "@/components/ui/separator";
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import {
  cn,
  daysAgo,
  formatDateOnly,
  formatDateTime,
  formatMoney,
  getUserTimeZone,
} from "@/lib/utils";
import {
  formatIndustry,
  formatMoneyFixed,
  formatPercent,
  getCommissionProgress,
  getLeaderboardRankStyle,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
  AnimatedStatValue,
  DataShell,
  DetailSection,
  EmptyState,
  FocusToolbar,
  InfoTooltip,
  Page,
  Pager,
  RowTable,
  StatsGrid,
  StatusPill,
  TableCard,
} from "@/components/app/shared";

export function DashboardPage({
  api,
  currentRole,
  currentUser,
  me,
  focusEmployee,
  toast,
  workspace,
  setWorkspace,
}) {
  const navigate = useNavigate();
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
              timeZone: getUserTimeZone(),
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
              dueTodayTotal: followupsTodayPage?.totalCount || dueToday.length,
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
                dueTodayTotal={state.data.dueTodayTotal}
                focusName={focusEmployee?.name || me?.name || `Employee #${currentUser.employeeId}`}
                isManagerScope={isManagerScope}
                metrics={scopeMetrics}
                onSeeAllFollowUps={() => navigate("/followups")}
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

export function truncateChartLabel(value, maxLength = 18) {
  const label = String(value ?? "");
  return label.length > maxLength ? `${label.slice(0, maxLength - 1)}...` : label;
}

export function DashboardCurrentScopeCard({
  commissionProgress,
  dueToday,
  dueTodayTotal = 0,
  focusName,
  isManagerScope,
  metrics,
  onSeeAllFollowUps,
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
                <div className="flex items-center justify-between gap-2">
                  <p className="text-[10px] uppercase tracking-[0.14em] text-slate-500">
                    Due today
                    {dueTodayTotal > dueToday.length ? ` (${dueToday.length}/${dueTodayTotal})` : ""}
                  </p>
                  <Button
                    className="h-7 px-2 text-[10px]"
                    type="button"
                    variant="ghost"
                    onClick={onSeeAllFollowUps}
                  >
                    See all
                  </Button>
                </div>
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

export function LeadTrendCard({ leadTrendPage, rows, setLeadTrendPage, tooltip }) {
  const pageSize = 10;
  const sortedRows = [...rows].sort((left, right) => new Date(right.date || 0) - new Date(left.date || 0));
  const visibleRows = sortedRows.slice((leadTrendPage - 1) * pageSize, leadTrendPage * pageSize);
  const chartRows = [...visibleRows].reverse().map((row) => ({
    count: Number(row.count || 0),
    date: formatDateOnly(row.date),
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
              <p className="truncate text-sm font-medium text-white">{formatDateOnly(row.date)}</p>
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
              <TableCell className="px-3 py-3 text-white">{formatDateOnly(row.date)}</TableCell>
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

export function DashboardLeaderboardCard({ rows }) {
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

export function RevenueGroupingCard({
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

export function RevenueGroupingChart({ grouping, page, setPage }) {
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

export function ChartCard({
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

export function LeaderboardList({ rows }) {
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

export function ScopeMetricsCard({ items }) {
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

export function PieChartCard({ items, labelKey, title, tooltip, valueKey }) {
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
