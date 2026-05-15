import {
  ArrowRight,
  Building2,
  CheckCircle2,
  PhoneOff,
  Plus,
  Search,
  ShoppingCart,
  Trash2,
  Users,
  XCircle,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useState,
} from "react";
import { useNavigate } from "react-router-dom";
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
  TableCell,
  TableRow,
} from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import {
  cn,
  formatDate,
  formatMoney,
} from "@/lib/utils";
import {
  industries,
  operationalPageSize,
  softDeletedCompanyError,
} from "@/lib/app-constants";
import {
  formatIndustry,
  formatPursuitPeriod,
  getSortParams,
  sortableColumn,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
  ConfirmationDialog,
  DataShell,
  EmptyState,
  Field,
  OperationalCue,
  Page,
  Pager,
  RowActionMenu,
  RowTable,
  TableCard,
} from "@/components/app/shared";

export function CompaniesPage({ api, currentRole, setWorkspace, toast }) {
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

export function CreateCompanyDialog({ api, modal, onRefresh, setModal, toast }) {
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

export function NoCallEntryDialog({ api, target, onRefresh, setTarget, toast }) {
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
