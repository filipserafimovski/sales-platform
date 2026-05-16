import {
  BarChart3,
  Lock,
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
import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
} from "@/components/ui/card";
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
import { Skeleton } from "@/components/ui/skeleton";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import {
  cn,
  formatDate,
  formatDateTime,
  formatMoney,
} from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  formatMoneyFixed,
  getSortParams,
  sortableColumn,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
  ConfirmationDialog,
  DataShell,
  DetailSection,
  EmptyState,
  Field,
  FocusToolbar,
  Metric,
  OperationalCue,
  Page,
  Pager,
  RowActionMenu,
  RowTable,
  StatusPill,
  TableCard,
} from "@/components/app/shared";

export function OrdersPage({ api, currentRole, currentUser, me, focusEmployee, setWorkspace, toast, workspace }) {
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
                      Delete order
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
                              className="order-lock-button"
                              data-state={activeOrderLocked ? "locked" : "unlocked"}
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
                        <Tooltip>
                          <TooltipTrigger asChild>
                            <Button
                              aria-label="Add order item"
                              disabled={activeOrderLocked}
                              size="icon-sm"
                              onClick={() => setModal({ type: "create-order-item", orderId: activeOrder.summary.id })}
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
                              disabled={activeOrderLocked || !activeOrder.items.length}
                              size="sm"
                              type="button"
                              variant="ghost"
                              onClick={hardDeleteAllOrderItems}
                            >
                              <ShoppingCart className="mr-1.5 h-4 w-4" />
                              Clear items
                            </Button>
                          </TooltipTrigger>
                          <TooltipContent>Delete all line items, but keep the order record.</TooltipContent>
                        </Tooltip>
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

export function OrderItemDialog({ api, modal, onRefresh, setModal, toast }) {
  const [products, setProducts] = useState([]);
  const [businessPolicy, setBusinessPolicy] = useState(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (modal?.type !== "create-order-item") {
      return;
    }

    api
      .getProducts({ page: 1, pageSize: operationalPageSize })
      .then((data) => setProducts(data.items || []))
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
