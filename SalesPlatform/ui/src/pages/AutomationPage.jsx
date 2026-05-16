import {
  BarChart3,
  Clock3,
  ClipboardList,
  Download,
  PhoneOff,
  RefreshCw,
  Users,
} from "lucide-react";
import {
  useEffect,
  useState,
} from "react";
import { Badge } from "@/components/ui/badge";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import { Separator } from "@/components/ui/separator";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";
import {
  DataShell,
  EmptyState,
  Page,
} from "@/components/app/shared";

export function AutomationPage({ api }) {
  const [state, setState] = useState({ data: [], error: "", loading: true });
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, error: "", loading: true }));

    api
      .getAutomationJobs()
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data: data || [], error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: [],
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api]);

  useEffect(() => {
    const interval = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(interval);
  }, []);

  const jobs = state.data || [];
  const registeredJobCount = jobs.filter((job) => job.hangfireRegistered).length;
  const isUsingLiveHangfire = jobs.length > 0 && registeredJobCount === jobs.length;
  const nextJob = jobs
    .map((job) => ({ ...job, remainingMs: getAutomationRemainingMs(job, now) }))
    .sort((first, second) => first.remainingMs - second.remainingMs)[0];

  return (
    <Page
      className="w-full max-w-[1280px]"
      title="Automation monitor"
      description="Recurring jobs, next execution windows, and the data each automation updates"
    >
      {state.error ? (
        <EmptyState title="Automation unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <Card className="overflow-hidden border-white/10 bg-[linear-gradient(135deg,rgba(18,86,215,0.16),transparent_38%),var(--panel)] shadow-xl">
            <CardContent className="grid gap-3 px-3 py-3 md:grid-cols-[1.15fr_0.85fr] md:px-4 md:py-4">
              <div className="min-w-0 space-y-2">
                <div className="flex items-center gap-2">
                  <Badge variant="secondary" className="border-sky-300/20 bg-sky-400/10 text-sky-100">
                    Hangfire Orchestrator
                  </Badge>
                  <Badge
                    variant="outline"
                    className={cn(
                      "border-white/10 bg-white/5 text-[10px]",
                      isUsingLiveHangfire ? "text-emerald-100" : "text-amber-100"
                    )}
                  >
                    {isUsingLiveHangfire ? "Live schedule" : "Configured schedule"}
                  </Badge>
                  <span className="text-xs text-[var(--muted-foreground)]">
                    {registeredJobCount}/{jobs.length || 0} jobs confirmed
                  </span>
                </div>
                <div>
                  <p className="text-sm font-medium text-white sm:text-base">
                    Live countdowns are driven by backend recurring job metadata.
                  </p>
                  <p className="mt-1 max-w-3xl text-xs leading-5 text-[var(--muted-foreground)] sm:text-sm">
                    The API reads Hangfire recurring jobs when Redis is available and falls back to the version-controlled schedule in `RecurringJobRegistrar`.
                  </p>
                </div>
              </div>
              <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] px-3 py-3">
                <div className="flex items-center gap-2">
                  <div className="flex h-7 w-7 items-center justify-center rounded-full border border-sky-300/20 bg-sky-400/10 text-sky-100">
                    <Clock3 className="h-3.5 w-3.5" />
                  </div>
                  <p className="text-[10px] font-semibold uppercase tracking-[0.22em] text-slate-400">Next automation</p>
                </div>
                {nextJob ? (
                  <div className="mt-2 flex items-end justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-white">{nextJob.title}</p>
                      <p className="truncate text-xs text-slate-400">{nextJob.kind}</p>
                    </div>
                    <p className="font-mono text-lg font-semibold text-sky-100 sm:text-2xl">
                      {formatCountdown(nextJob.remainingMs)}
                    </p>
                  </div>
                ) : (
                  <p className="mt-2 text-sm text-slate-400">Loading schedule...</p>
                )}
              </div>
            </CardContent>
          </Card>

          <DataShell
            loading={state.loading}
            skeleton={
              <div className="grid gap-3 lg:grid-cols-3">
                {Array.from({ length: 6 }).map((_, index) => (
                  <Skeleton key={index} className="h-44" />
                ))}
              </div>
            }
          >
            <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
              {jobs.map((job) => {
                const Icon = getAutomationIcon(job);
                const remainingMs = getAutomationRemainingMs(job, now);
                const progress = getAutomationProgress(job, now);

                return (
                  <Card key={job.id} className="border-white/10 bg-[var(--panel)] shadow-xl" size="sm">
                    <CardHeader className="px-3 pb-0 md:px-4">
                      <div className="flex items-start justify-between gap-3">
                        <div className="flex min-w-0 gap-3">
                          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border border-sky-300/20 bg-sky-400/10 text-sky-100">
                            <Icon className="h-4 w-4" />
                          </div>
                          <div className="min-w-0">
                            <CardTitle className="truncate text-sm text-white">{job.title}</CardTitle>
                            <CardDescription className="truncate text-xs">{job.kind}</CardDescription>
                          </div>
                        </div>
                        <Badge variant="outline" className="shrink-0 border-white/10 bg-white/5 text-[10px] text-slate-300">
                          {job.cadence}
                        </Badge>
                      </div>
                    </CardHeader>
                    <CardContent className="space-y-3 px-3 py-3 md:px-4">
                      <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] px-3 py-2.5">
                        <div className="flex items-end justify-between gap-3">
                          <div className="flex min-w-0 items-center gap-2">
                            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full border border-sky-300/20 bg-sky-400/10 text-sky-100">
                              <Clock3 className="h-4 w-4" />
                            </div>
                            <div className="min-w-0">
                              <p className="text-[10px] uppercase tracking-[0.18em] text-slate-500">Next run in</p>
                              <p className="mt-1 font-mono text-xl font-semibold text-white">
                                {formatCountdown(remainingMs)}
                              </p>
                            </div>
                          </div>
                          <p className="text-right text-xs text-slate-400">{job.lastState || "Pending"}</p>
                        </div>
                        <Progress value={progress} className="mt-2 h-1.5" />
                      </div>
                      <p className="min-h-10 text-xs leading-5 text-[var(--muted-foreground)]">{job.description}</p>
                      <Separator className="bg-white/10" />
                      <div className="grid grid-cols-2 gap-2 text-xs">
                        <div className="min-w-0">
                          <p className="text-slate-500">Touches</p>
                          <p className="truncate text-slate-300">{job.touches}</p>
                        </div>
                        <div className="min-w-0 text-right">
                          <p className="text-slate-500">Last state</p>
                          <p className="truncate text-slate-300">{job.lastState || "Pending"}</p>
                        </div>
                      </div>
                    </CardContent>
                  </Card>
                );
              })}
            </div>
          </DataShell>
        </div>
      )}
    </Page>
  );
}

export function getAutomationIcon(job) {
  if (job.id?.includes("no-call")) {
    return PhoneOff;
  }

  if (job.id?.includes("lead")) {
    return ClipboardList;
  }

  if (job.id?.includes("report")) {
    return Download;
  }

  if (job.id?.includes("reviewer")) {
    return Users;
  }

  if (job.id?.includes("leaderboard") || job.id?.includes("summary")) {
    return BarChart3;
  }

  return RefreshCw;
}

export function getAutomationRemainingMs(job, now) {
  const nextTime = getEffectiveAutomationNextTime(job, now);
  if (!Number.isFinite(nextTime)) {
    return 0;
  }

  return Math.max(0, nextTime - now);
}

export function getEffectiveAutomationNextTime(job, now) {
  const configuredNext = new Date(job.nextExecutionUtc).getTime();
  if (!Number.isFinite(configuredNext)) {
    return Number.NaN;
  }

  if (configuredNext > now) {
    return configuredNext;
  }

  if (job.cron?.startsWith("*/5")) {
    const intervalMs = 5 * 60 * 1000;
    const elapsedIntervals = Math.floor((now - configuredNext) / intervalMs) + 1;
    return configuredNext + elapsedIntervals * intervalMs;
  }

  if (job.cron === "0 2 1 * *") {
    const next = new Date(configuredNext);
    while (next.getTime() <= now) {
      next.setUTCMonth(next.getUTCMonth() + 1);
    }
    return next.getTime();
  }

  const dayMs = 24 * 60 * 60 * 1000;
  const elapsedDays = Math.floor((now - configuredNext) / dayMs) + 1;
  return configuredNext + elapsedDays * dayMs;
}

export function getAutomationCadenceMs(job, now) {
  if (job.cron?.startsWith("*/5")) {
    return 5 * 60 * 1000;
  }

  if (job.cron === "0 2 1 * *") {
    const next = new Date(getEffectiveAutomationNextTime(job, now));
    const previous = new Date(Date.UTC(next.getUTCFullYear(), next.getUTCMonth() - 1, 1, 2, 0, 0));
    return Math.max(1, next.getTime() - previous.getTime());
  }

  return 24 * 60 * 60 * 1000;
}

export function getAutomationProgress(job, now) {
  const cadenceMs = getAutomationCadenceMs(job, now);
  const remainingMs = getAutomationRemainingMs(job, now);
  return Math.max(0, Math.min(100, 100 - (remainingMs / cadenceMs) * 100));
}

export function formatCountdown(ms) {
  if (ms <= 0) {
    return "00:00:00";
  }

  const totalSeconds = Math.floor(ms / 1000);
  const days = Math.floor(totalSeconds / 86400);
  const hours = Math.floor((totalSeconds % 86400) / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  const time = [hours, minutes, seconds].map((part) => String(part).padStart(2, "0")).join(":");

  return days ? `${days}d ${time}` : time;
}
