import {
  BriefcaseBusiness,
  LayoutDashboard,
  RefreshCw,
  UserX,
  Users,
  Pencil,
  Target,
} from "lucide-react";
import {
  useEffect,
  useMemo,
  useState,
} from "react";
import { useNavigate } from "react-router-dom";
import {
  Alert,
  AlertDescription,
  AlertTitle,
} from "@/components/ui/alert";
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
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import {
  formatDate,
  formatRole,
  initials,
} from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  clearWorkspaceFocus,
  compactEmployee,
  getSortParams,
  normalizeEmployee,
  sortableColumn,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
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

export function TeamPage({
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
