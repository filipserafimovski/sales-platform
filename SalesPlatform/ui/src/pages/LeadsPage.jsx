import {
  ChevronDown,
  Lock,
  PhoneOff,
  Plus,
  Search,
  ShoppingCart,
  Trash2,
  Unlock,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useRef,
  useState,
} from "react";
import {
  useLocation,
  useNavigate,
} from "react-router-dom";
import { toast as sonnerToast } from "sonner";
import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { Textarea } from "@/components/ui/textarea";
import {
  formatDate,
  formatDateTime,
  formatMoney,
  localDateTimeToUtcIso,
  todayInputValue,
} from "@/lib/utils";
import {
  followupResults,
  industries,
  leadStatuses,
  operationalPageSize,
  softDeletedLeadTargetError,
} from "@/lib/app-constants";
import {
  formatLeadContactLine,
  formatLeadStatus,
  getSortParams,
  requiresRepScope,
} from "@/lib/app-helpers";
import {
  DatePickerField,
  SelectField,
} from "@/components/app/fields";
import {
  ConfirmationDialog,
  DataShell,
  DetailSection,
  EmptyState,
  EmployeeSearchField,
  Field,
  FocusToolbar,
  Metric,
  Page,
  Pager,
  SortSelect,
  StatusBadge,
  StatusPill,
  TableCard,
  toDatetimeLocal,
} from "@/components/app/shared";
import { OrderItemDialog } from "@/pages/OrdersPage";

const salesRepRoles = ["SalesRep"];

export function LeadsPage({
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
  const scopeEmployeeIdRef = useRef(scope.employeeId);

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
    if (scopeEmployeeIdRef.current !== scope.employeeId) {
      scopeEmployeeIdRef.current = scope.employeeId;
      setActiveLead(null);

      if (page !== 1) {
        setPage(1);
        return;
      }
    }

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
        api.getFollowUpsByLead(lead.id, { page: 1, pageSize: operationalPageSize }),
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
      ? [focusEmployee, me].filter(Boolean).find(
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
    ? currentRole === "SalesRep"
      ? [me].filter(Boolean)
      : [leadOwner].filter(Boolean)
    : currentRole === "SalesRep"
      ? [me].filter(Boolean)
      : [focusEmployee].filter((item) => item?.role === "SalesRep");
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
                                            className="order-lock-button"
                                            data-state={activeLeadOrderLocked ? "locked" : "unlocked"}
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
                                      <Tooltip>
                                        <TooltipTrigger asChild>
                                          <Button
                                            aria-label="Add order item"
                                            disabled={activeLeadOrderLocked}
                                            size="icon-sm"
                                            type="button"
                                            onClick={() =>
                                              setModal({
                                                type: "create-order-item",
                                                orderId: activeLeadDetail.order.id,
                                              })
                                            }
                                          >
                                            <Plus className="h-4 w-4" />
                                          </Button>
                                        </TooltipTrigger>
                                        <TooltipContent>Add line item.</TooltipContent>
                                      </Tooltip>
                                      <Tooltip>
                                        <TooltipTrigger asChild>
                                          <Button
                                            aria-label="Clear order line items"
                                            className="text-amber-200 hover:bg-amber-400/15 hover:text-amber-100"
                                            disabled={activeLeadOrderLocked || !activeLeadDetail.orderItems.length}
                                            size="sm"
                                            type="button"
                                            variant="ghost"
                                            onClick={hardDeleteAllLeadOrderItems}
                                          >
                                            <ShoppingCart className="mr-1.5 h-4 w-4" />
                                            Clear items
                                          </Button>
                                        </TooltipTrigger>
                                        <TooltipContent>Delete all line items, but keep the order record.</TooltipContent>
                                      </Tooltip>
                                    </>
                                  ) : null}
                                  {currentRole === "Admin" ? (
                                    <Button
                                      aria-label="Delete order"
                                      className="text-red-400 hover:bg-red-500/20 hover:text-red-300"
                                      size="sm"
                                      type="button"
                                      variant="ghost"
                                      onClick={softDeleteLeadOrder}
                                    >
                                      <Trash2 className="mr-1.5 h-4 w-4" />
                                      Delete order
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

export function LeadDialogs({
  activeLead,
  api,
  assignableFollowupEmployees,
  currentRole,
  currentUser,
  modal,
  onRefresh,
  scopeEmployee,
  setModal,
  setWorkspace,
  toast,
}) {
  const [saving, setSaving] = useState(false);
  const [complianceError, setComplianceError] = useState("");
  const [leadCompanyIndustry, setLeadCompanyIndustry] = useState("0");
  const [leadSalesRep, setLeadSalesRep] = useState(null);

  useEffect(() => {
    if (modal?.type === "create-lead") {
      setLeadCompanyIndustry("0");
      setLeadSalesRep(scopeEmployee?.role === "SalesRep" ? scopeEmployee : null);
    }
  }, [modal?.type, scopeEmployee]);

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
              const salesRepId =
                currentRole === "SalesRep"
                  ? currentUser.employeeId
                  : currentRole === "Admin"
                    ? leadSalesRep?.id
                    : null;

              if (currentRole === "Admin" && !salesRepId) {
                toast.show("Select a sales rep before logging the lead.", "danger");
                return;
              }

              setSaving(true);
              setComplianceError("");
              try {
                await api.createLead({
                  companyCustomIndustryName:
                    companyIndustry === 4 ? formData.get("companyCustomIndustryName") : null,
                  companyIndustry,
                  companyName: formData.get("companyName"),
                  email: formData.get("email"),
                  initialFollowUpDueAt: localDateTimeToUtcIso(formData.get("initialFollowUpDueAt")),
                  initialFollowUpNotes: formData.get("initialFollowUpNotes") || null,
                  name: formData.get("name"),
                  phone: formData.get("phone") || null,
                  salesRepId: salesRepId ? Number(salesRepId) : null,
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
              <div className="md:col-span-2">
                <EmployeeSearchField
                  api={api}
                  allowedRoles={salesRepRoles}
                  currentRole={currentRole}
                  enabled={modal?.type === "create-lead"}
                  label="Assigned sales rep"
                  selectedEmployee={leadSalesRep}
                  onSelect={setLeadSalesRep}
                />
              </div>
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
        currentRole={currentRole}
        modal={modal}
        onRefresh={onRefresh}
        setModal={setModal}
        setWorkspace={setWorkspace}
        toast={toast}
      />
    </>
  );
}

export function FollowupDialogs({
  activeLead,
  api,
  assignableEmployees,
  currentRole,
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
  const [followupAssignee, setFollowupAssignee] = useState(null);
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
      setFollowupAssignee(null);
      return;
    }

    setFollowupAssignee((current) => current || assignableEmployees[0] || null);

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
                const assignedTo = Number(followupAssignee?.id || formData.get("assignedTo") || 0);

                if (!assignedTo) {
                  toast.show("Select a sales rep before scheduling the follow-up.", "danger");
                  return;
                }

                await api.createFollowUp({
                  assignedTo,
                  dueAt: localDateTimeToUtcIso(formData.get("dueAt")),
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
            <EmployeeSearchField
              api={api}
              allowedRoles={salesRepRoles}
              currentRole={currentRole}
              enabled={modal?.type === "create-followup"}
              fetchEmployees={currentRole === "SalesRep" ? api.getMyTeam : undefined}
              label="Assignee"
              readOnly={false}
              selectedEmployee={followupAssignee}
              onSelect={setFollowupAssignee}
            />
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
                const nextDueAt = localDateTimeToUtcIso(nextDueAtInput);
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
                    completedAt: localDateTimeToUtcIso(formData.get("completedAt")),
                    newFollowUpDueAt: result === 0 && newDue ? localDateTimeToUtcIso(newDue) : null,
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
