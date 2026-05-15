import {
  ClipboardList,
  Download,
  Plus,
  RefreshCw,
  Users,
} from "lucide-react";
import {
  useEffect,
  useMemo,
  useState,
} from "react";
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
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import {
  endOfDayIso,
  formatDate,
  getUserTimeZone,
  parseApiDateTime,
  startOfDayIso,
  todayInputValue,
} from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  compactEmployee,
  formatReportStatus,
  getSortParams,
  sortableColumn,
} from "@/lib/app-helpers";
import { DatePickerField } from "@/components/app/fields";
import {
  DataShell,
  EmptyState,
  EmployeeSearchField,
  Field,
  OperationalCue,
  Page,
  Pager,
  RowTable,
  StatusPill,
  TableCard,
  reportBadgeVariant,
} from "@/components/app/shared";

export function isRestrictedDownloadWebView() {
  const userAgent = navigator.userAgent || "";

  return /Instagram|FBAN|FBAV|FB_IAB|Line\/|LinkedInApp|Twitter|wv\)/i.test(userAgent);
}

export async function downloadActivityReportFile(api, reportId, options = {}) {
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

export function ReportActionButton({ downloading, onDownload, onRefresh, report }) {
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

export function formatReportRange(startDate, endDate) {
  const start = parseApiDateTime(startDate);
  const end = parseApiDateTime(endDate);
  const dayMs = 24 * 60 * 60 * 1000;

  if (!Number.isFinite(start.getTime()) || !Number.isFinite(end.getTime())) {
    return `${formatDate(startDate)} - ${formatDate(endDate)}`;
  }

  const inclusiveDays = Math.max(1, Math.ceil((end.getTime() - start.getTime()) / dayMs));
  const inclusiveEnd = new Date(start);
  inclusiveEnd.setDate(inclusiveEnd.getDate() + inclusiveDays - 1);

  return `${formatDate(start)} - ${formatDate(inclusiveEnd)}`;
}

export function ReportsPage({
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
                          {formatReportRange(report.startDate, report.endDate)}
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
                      {formatReportRange(report.startDate, report.endDate)}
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
                  endOfDayIso(formData.get("endDate")),
                  getUserTimeZone()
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
              enabled={modal}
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
