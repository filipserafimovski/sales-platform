import {
  ArrowRight,
  ArrowUpDown,
  CheckCircle2,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  Download,
  Info,
  MoreHorizontal,
  RefreshCw,
  Trash2,
  UserX,
  Pencil,
  Target,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useRef,
  useState,
} from "react";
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
import {
  Field as UiField,
  FieldContent,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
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
import { Skeleton } from "@/components/ui/skeleton";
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
import {
  cn,
  formatRole,
  parseApiDateTime,
} from "@/lib/utils";
import {
  operationalPageSize,
  pageSizeOptions,
} from "@/lib/app-constants";
import {
  compactEmployee,
  formatLeadStatus,
  formatReportStatus,
  normalizeEmployee,
} from "@/lib/app-helpers";
import { SelectField } from "@/components/app/fields";

export function DataShell({ children, loading, skeleton }) {
  if (loading) {
    return skeleton;
  }

  return children;
}

export function SectionHeading({ title, description, action }) {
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

export function Page({ action, children, className = "", description, title }) {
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

export function parseFormattedNumber(value) {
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

export function AnimatedStatValue({ value }) {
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

export function StatsGrid({ contentClassName = "", items }) {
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

export function InfoTooltip({ content }) {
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

export function ConfirmationDialog({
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

export function FocusToolbar({ api, currentRole, focusEmployee, setWorkspace }) {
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

export function EmployeeSearchField({
  api,
  allowedRoles,
  currentRole,
  enabled = true,
  fetchEmployees,
  label = "Employee",
  onSelect,
  readOnly,
  selectedEmployee,
}) {
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const deferredSearch = useDeferredValue(search);
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const selectedEmployeeRef = useRef(selectedEmployee);
  const loadEmployees = fetchEmployees || api.getEmployees;
  const readOnlyField = readOnly ?? currentRole === "SalesRep";

  useEffect(() => {
    selectedEmployeeRef.current = selectedEmployee;
  }, [selectedEmployee]);

  useEffect(() => {
    if (!enabled || readOnlyField) {
      return undefined;
    }

    let active = true;
    setState((current) => ({ ...current, loading: true }));

    loadEmployees({ page, pageSize: operationalPageSize, search: deferredSearch })
      .then((data) => {
        if (!active) {
          return;
        }

        const items = (data.items || [])
          .map(normalizeEmployee)
          .filter(Boolean)
          .filter((employee) => allowedRoles.includes(employee.role));

        setState({ data: { ...data, items }, error: "", loading: false });

        if (!selectedEmployeeRef.current && items.length) {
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
  }, [allowedRoles, deferredSearch, enabled, loadEmployees, onSelect, page, readOnlyField]);

  useEffect(() => {
    setPage(1);
  }, [deferredSearch]);

  if (readOnlyField) {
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

export function EmptyState({ action, description, title }) {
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

export function OperationalCue({ items }) {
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

export function StatusPill({ children, tone = "neutral" }) {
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

export function Pager({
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

export function PageSizeSelect({ pageSize, setPage, setPageSize }) {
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

export function SortSelect({ className, options, setPage, setSort, sort }) {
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

export function TableCard({ children, description, title, action, tooltip, className }) {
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

export function DetailSection({ action, children, description, title, tooltip }) {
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

export function RowTable({ columns, rows, emptyMessage = "No rows returned." }) {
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

export function StatusBadge({ status }) {
  const label = formatLeadStatus(status);
  const tone =
    label === "Won" ? "success" : label === "Lost" ? "danger" : label === "Qualified" ? "accent" : "neutral";

  return <StatusPill tone={tone}>{label}</StatusPill>;
}

export function reportBadgeVariant(status) {
  const label = formatReportStatus(status);
  if (label === "Completed") {
    return "success";
  }

  if (label === "Failed") {
    return "danger";
  }

  return "accent";
}

export function RowActionMenu({ items }) {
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

export function Metric({ compact = false, label, value }) {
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

export function Field({ children, className, label }) {
  return (
    <UiField className={className}>
      <FieldLabel className="text-slate-200">{label}</FieldLabel>
      <FieldContent>{children}</FieldContent>
    </UiField>
  );
}

export function toDatetimeLocal(value) {
  if (!value) {
    return "";
  }

  const date = parseApiDateTime(value);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");

  return `${year}-${month}-${day}T${hours}:${minutes}`;
}
