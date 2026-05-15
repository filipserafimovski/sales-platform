import {
  CalendarDays,
  ClipboardList,
  Plus,
  Trash2,
  Users,
} from "lucide-react";
import {
  useEffect,
  useState,
} from "react";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
} from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import { formatDateTime } from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  loadAllPages,
  requiresRepScope,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";
import {
  ConfirmationDialog,
  DataShell,
  EmptyState,
  FocusToolbar,
  OperationalCue,
  Page,
  Pager,
  RowActionMenu,
  RowTable,
  StatusPill,
  TableCard,
} from "@/components/app/shared";
import { FollowupDialogs } from "@/pages/LeadsPage";

export function FollowUpsPage({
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
