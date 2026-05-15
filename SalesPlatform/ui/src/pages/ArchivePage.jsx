import {
  ArchiveRestore,
  RefreshCw,
  Search,
  ShieldAlert,
  Trash2,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useMemo,
  useState,
} from "react";
import { Navigate } from "react-router-dom";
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
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import {
  cn,
  formatDate,
  formatMoney,
  formatRole,
  normalizeRole,
} from "@/lib/utils";
import {
  defaultSort,
  operationalPageSize,
} from "@/lib/app-constants";
import {
  formatCompanyIndustry,
  formatLeadStatus,
  formatMoneyFixed,
  getSortParams,
  sortableColumn,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
  DataShell,
  EmptyState,
  OperationalCue,
  Page,
  Pager,
  RowActionMenu,
  RowTable,
  StatusBadge,
  StatusPill,
  TableCard,
} from "@/components/app/shared";

export function getArchiveRecordTitle(entityKey, item) {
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

export function getArchiveRestoreImpact(entityKey) {
  if (entityKey === "employees") {
    return "Reactivation makes the employee available to active team workflows again. Operational references removed during deletion are not rebuilt automatically.";
  }

  return "Restore clears the archive marker on this record only. Operational references that were soft-deleted during the original deletion are not restored automatically.";
}

export function getArchiveHardDeleteImpact(entityKey) {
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

export function getArchiveDefaultSort(entityKey) {
  return {
    companies: { sortBy: "Name", sortDirection: "asc" },
    contacts: { sortBy: "Name", sortDirection: "asc" },
    employees: { sortBy: "Name", sortDirection: "asc" },
    leads: { sortBy: "CreatedAt", sortDirection: "desc" },
    orders: { sortBy: "CreatedAt", sortDirection: "desc" },
    products: { sortBy: "CreatedAt", sortDirection: "desc" },
  }[entityKey] || defaultSort;
}

export function getArchiveTableColumns(entityKey, sort, setSort, setPage) {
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

export function getArchiveRecordMeta(entityKey, item) {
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

export function ArchivePage({ api, currentRole, toast }) {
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
