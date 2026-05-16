import {
  CalendarDays,
  ClipboardList,
  PhoneOff,
  Search,
  Trash2,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useState,
} from "react";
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
import { formatDate } from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  getSortParams,
  sortableColumn,
} from "@/lib/app-helpers";
import {
  DataShell,
  EmptyState,
  OperationalCue,
  Page,
  Pager,
  RowTable,
  TableCard,
} from "@/components/app/shared";

export function NoCallPage({ api, currentRole, toast }) {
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
