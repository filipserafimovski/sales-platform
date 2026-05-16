import {
  ArrowRight,
  ClipboardCopy,
  Clock3,
  LoaderCircle,
  ShieldCheck,
} from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Field as UiField, FieldContent, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { createApi } from "@/lib/api";
import { cn, decodeJwt, normalizeRole } from "@/lib/utils";

const reviewerSessionKey = "sales-platform-ui-v2-reviewer-session";
const defaultWorkspace = { dashboardRange: 30, focusEmployee: null, focusEmployeeId: null };
const turnstileScriptId = "sales-platform-turnstile-script";

const stageCopy = {
  idle: {
    badge: "neutral",
    description: "Pass Turnstile, then start an isolated reviewer session.",
    label: "Ready to start",
  },
  failed: {
    badge: "danger",
    description: "Provisioning failed. Start a fresh reviewer session to try again.",
    label: "Failed",
  },
  provisioning_database: {
    badge: "accent",
    description: "Creating an isolated MySQL database for this reviewer session.",
    label: "Provisioning database",
  },
  queued: {
    badge: "neutral",
    description: "Verification passed. The reviewer environment is queued for provisioning.",
    label: "Queued",
  },
  ready: {
    badge: "success",
    description: "Credentials are ready. This reviewer environment expires one hour after creation.",
    label: "Ready",
  },
  restoring: {
    badge: "neutral",
    description: "Restoring the current reviewer session.",
    label: "Restoring",
  },
  seeding: {
    badge: "accent",
    description: "Applying seed data and generating reviewer credentials.",
    label: "Seeding",
  },
  verifying: {
    badge: "accent",
    description: "Verifying the Turnstile challenge before provisioning starts.",
    label: "Verifying",
  },
};

const provisioningStages = ["queued", "provisioning_database", "seeding", "ready"];

function loadStoredReviewerSessionId() {
  try {
    return sessionStorage.getItem(reviewerSessionKey) || "";
  } catch {
    return "";
  }
}

function saveStoredReviewerSessionId(sessionId) {
  try {
    if (sessionId) {
      sessionStorage.setItem(reviewerSessionKey, sessionId);
      return;
    }

    sessionStorage.removeItem(reviewerSessionKey);
  } catch {
    // Ignore storage failures and keep the current in-memory session.
  }
}

function useTurnstile(siteKey, onTokenChange, resetKey) {
  const hostRef = useRef(null);
  const widgetIdRef = useRef(null);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    onTokenChange("");
  }, [onTokenChange, resetKey]);

  useEffect(() => {
    if (!siteKey || !hostRef.current) {
      return undefined;
    }

    let cancelled = false;

    function renderWidget() {
      if (cancelled || !hostRef.current || !window.turnstile || widgetIdRef.current != null) {
        return;
      }

      widgetIdRef.current = window.turnstile.render(hostRef.current, {
        callback(token) {
          onTokenChange(token);
        },
        "error-callback"() {
          onTokenChange("");
        },
        "expired-callback"() {
          onTokenChange("");
        },
        sitekey: siteKey,
        theme: "dark",
      });
      setReady(true);
    }

    function handleScriptLoad() {
      renderWidget();
    }

    const existingScript = document.getElementById(turnstileScriptId);
    if (window.turnstile) {
      renderWidget();
    } else if (existingScript) {
      existingScript.addEventListener("load", handleScriptLoad);
    } else {
      const script = document.createElement("script");
      script.id = turnstileScriptId;
      script.src = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
      script.async = true;
      script.defer = true;
      script.addEventListener("load", handleScriptLoad);
      document.head.appendChild(script);
    }

    return () => {
      cancelled = true;

      const script = document.getElementById(turnstileScriptId);
      script?.removeEventListener("load", handleScriptLoad);

      if (widgetIdRef.current != null && window.turnstile) {
        window.turnstile.remove(widgetIdRef.current);
      }

      widgetIdRef.current = null;
      setReady(false);
    };
  }, [onTokenChange, siteKey]);

  useEffect(() => {
    if (widgetIdRef.current == null || !window.turnstile) {
      return;
    }

    window.turnstile.reset(widgetIdRef.current);
  }, [resetKey]);

  return { hostRef, ready };
}

function getStatusTone(status) {
  return stageCopy[status]?.badge || "neutral";
}

function getStatusLabel(status) {
  return stageCopy[status]?.label || "Provisioning";
}

function getStatusDescription(status) {
  return stageCopy[status]?.description || "Preparing a reviewer environment.";
}

function getProvisioningProgress(stage) {
  const index = provisioningStages.indexOf(stage);
  if (index < 0) {
    return 0;
  }

  return Math.round(((index + 1) / provisioningStages.length) * 100);
}

function getInitialCredentials(sessionState) {
  const credentials = sessionState?.credentials;
  if (!credentials) {
    return { email: "", password: "" };
  }

  return {
    email: credentials.adminEmail,
    password: credentials.adminPassword,
  };
}

function parseApiUtcDate(value) {
  if (!value) {
    return null;
  }

  if (value instanceof Date) {
    return value;
  }

  const normalized =
    typeof value === "string" && !/[zZ]|[+-]\d{2}:\d{2}$/.test(value) ? `${value}Z` : value;
  const parsed = new Date(normalized);

  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

function isSessionExpired(expiresAtUtc) {
  const expiresAt = parseApiUtcDate(expiresAtUtc);
  return expiresAt ? expiresAt.getTime() <= Date.now() : false;
}

function formatReviewerExpiresAt(expiresAtUtc) {
  const expiresAt = parseApiUtcDate(expiresAtUtc);
  if (!expiresAt) {
    return "—";
  }

  return new Intl.DateTimeFormat("en-US", {
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    month: "short",
    year: "numeric",
  }).format(expiresAt);
}

function Field({ children, label }) {
  return (
    <UiField className="gap-2">
      <FieldLabel className="text-slate-200">{label}</FieldLabel>
      <FieldContent>{children}</FieldContent>
    </UiField>
  );
}

export function PublicAccessPage({ context, themeToggle }) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [loginError, setLoginError] = useState("");
  const [loginLoading, setLoginLoading] = useState(false);
  const [provisioningError, setProvisioningError] = useState("");
  const [provisioningLoading, setProvisioningLoading] = useState(false);
  const [turnstileToken, setTurnstileToken] = useState("");
  const [turnstileResetKey, setTurnstileResetKey] = useState(0);
  const [sessionId, setSessionId] = useState(() => loadStoredReviewerSessionId());
  const [sessionState, setSessionState] = useState(null);
  const [loadingSession, setLoadingSession] = useState(false);
  const turnstileSiteKey = window.__APP_CONFIG__?.turnstileSiteKey || "";
  const reviewerExpired = isSessionExpired(sessionState?.expiresAtUtc);
  const reviewerReady =
    sessionState?.status === "ready" && sessionState?.credentials && !reviewerExpired;
  const reviewerProvisioning =
    Boolean(sessionState)
    && !reviewerReady
    && !reviewerExpired
    && sessionState?.stage !== "failed";
  const publicApi = useMemo(() => createApi(null, null), []);
  const reviewerApi = useMemo(
    () => createApi(null, reviewerReady && !reviewerExpired ? sessionId || null : null),
    [reviewerExpired, reviewerReady, sessionId]
  );
  const { hostRef, ready: turnstileReady } = useTurnstile(
    turnstileSiteKey,
    setTurnstileToken,
    turnstileResetKey
  );

  useEffect(() => {
    const initialCredentials = getInitialCredentials(sessionState);

    if (!initialCredentials.email || reviewerExpired) {
      return;
    }

    setEmail(initialCredentials.email);
    setPassword(initialCredentials.password);
  }, [reviewerExpired, sessionState]);

  useEffect(() => {
    if (!sessionId) {
      setSessionState(null);
      return undefined;
    }

    let active = true;
    let timeoutId = 0;

    async function loadSession() {
      setLoadingSession(true);

      try {
        const nextSession = await publicApi.getReviewerSession(sessionId);
        if (!active) {
          return;
        }

        setSessionState(nextSession);
        setProvisioningError("");

        const isReady = nextSession?.stage === "ready";
        const isFailed = nextSession?.stage === "failed";
        const isExpired = isSessionExpired(nextSession?.expiresAtUtc);

        timeoutId = window.setTimeout(
          loadSession,
          !isReady && !isFailed && !isExpired ? 2500 : 15000
        );
        if (isExpired) {
          setTurnstileResetKey((value) => value + 1);
        }
      } catch (error) {
        if (!active) {
          return;
        }

        const errorMessage = error instanceof Error ? error.message : String(error);
        const errorStatus =
          error && typeof error === "object" && "status" in error ? Number(error.status) : 0;

        if (errorStatus === 429) {
          setProvisioningError(errorMessage);
          timeoutId = window.setTimeout(loadSession, 5000);
          return;
        }

        saveStoredReviewerSessionId("");
        setSessionId("");
        setSessionState(null);
        setProvisioningError(errorMessage);
      } finally {
        if (active) {
          setLoadingSession(false);
        }
      }
    }

    loadSession();

    return () => {
      active = false;
      window.clearTimeout(timeoutId);
    };
  }, [publicApi, sessionId]);

  async function onLogin(event) {
    event.preventDefault();

    if (reviewerProvisioning) {
      setLoginError("The reviewer workspace is still provisioning. Wait for it to become ready.");
      return;
    }

    setLoginLoading(true);
    setLoginError("");

    try {
      const result = await reviewerApi.login(email, password);
      const token = result?.token || result?.accessToken || result?.jwt;

      if (!token) {
        throw new Error("Login succeeded but no token was returned.");
      }

      const user = decodeJwt(token);

      context.setSession({
        displayName: `Employee #${user.employeeId}`,
        reviewerSessionId: sessionState?.status === "ready" ? sessionState.sessionId : null,
        token,
        user: { ...user, role: normalizeRole(user.role) },
      });
      context.setWorkspace(defaultWorkspace);
    } catch (error) {
      setLoginError(error instanceof Error ? error.message : String(error));
    } finally {
      setLoginLoading(false);
    }
  }

  async function startProvisioning() {
    if (reviewerProvisioning || reviewerReady) {
      return;
    }

    setProvisioningLoading(true);
    setProvisioningError("");
    setLoginError("");

    try {
      if (sessionId) {
        saveStoredReviewerSessionId("");
        setSessionId("");
        setSessionState(null);
      }

      const nextSession = await publicApi.startReviewerSession(turnstileToken);
      setSessionId(nextSession.sessionId);
      setSessionState(nextSession);
      saveStoredReviewerSessionId(nextSession.sessionId);
    } catch (error) {
      setProvisioningError(error instanceof Error ? error.message : String(error));
      setTurnstileResetKey((value) => value + 1);
    } finally {
      setProvisioningLoading(false);
    }
  }

  function copyValue(value, label) {
    navigator.clipboard
      .writeText(value)
      .then(() => context.toast.show(`${label} copied.`))
      .catch(() => context.toast.show(`Could not copy ${label.toLowerCase()}.`, "danger"));
  }

  function useCredentials(nextEmail, nextPassword) {
    setEmail(nextEmail);
    setPassword(nextPassword);
  }

  const effectiveStage = provisioningLoading
    ? "verifying"
    : sessionState?.stage || (loadingSession && sessionId ? "restoring" : "idle");
  const expiresAt = sessionState?.expiresAtUtc
    ? formatReviewerExpiresAt(sessionState.expiresAtUtc)
    : null;
  const hasUsableSession = Boolean(reviewerReady);
  const hasBlockedSession = Boolean(
    sessionState && !reviewerExpired && sessionState.stage !== "failed"
  );
  const canProvisionNewSession = !hasBlockedSession;
  const canStartProvisioning = Boolean(
    turnstileSiteKey
      && turnstileReady
      && turnstileToken
      && !provisioningLoading
      && !loadingSession
      && !hasBlockedSession
  );
  const showSessionRestoreMessage = loadingSession && !reviewerReady && effectiveStage === "restoring";
  const provisioningProgress = getProvisioningProgress(effectiveStage);
  return (
    <main className="app-shell flex min-h-screen items-center justify-center">
      <div className="w-full max-w-5xl">
        <Card className="overflow-hidden border-white/10 bg-[var(--panel)] shadow-2xl ring-1 ring-white/5 backdrop-blur-xl">
          <CardHeader className="px-4 pb-0 pt-4 md:px-6 md:pt-5">
            <div className="flex flex-col gap-2">
              <div className="flex items-start justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="rounded-full border border-[rgba(59,179,255,0.28)] bg-[rgba(18,86,215,0.18)] px-2.5 py-1 text-[10px] font-medium uppercase tracking-[0.16em] text-blue-100">
                    Sales Platform Demo
                  </span>
                  <span className="text-[11px] text-slate-400">by Filip Serafimovski</span>
                </div>
                {themeToggle}
              </div>
              <CardTitle className="text-xl text-white md:text-3xl">
                B2B sales operations workspace.
              </CardTitle>
              <CardDescription className="max-w-3xl text-sm text-slate-400">
                This app simulates a SaaS sales workspace with role-based access, lead workflows,
                follow-ups, orders, catalog management, reporting, and revenue analytics.
              </CardDescription>
            </div>
          </CardHeader>
          <CardContent className="space-y-4 px-4 pb-5 pt-4 md:px-6 md:pb-6 md:pt-5">
            <Card className="overflow-hidden border-[rgba(59,179,255,0.24)] bg-[linear-gradient(135deg,rgba(18,86,215,0.22),transparent_42%),var(--panel-soft)] shadow-none" size="sm">
              <CardContent className="grid gap-3 px-3 py-3 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-center md:px-4 md:py-4">
                <div className="min-w-0 space-y-1.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="text-[10px] font-medium uppercase tracking-[0.16em] text-slate-500">
                      Reviewer Access
                    </span>
                  </div>
                  <h2 className="text-base font-semibold text-white md:text-xl">
                    Provision an isolated workspace, then sign in.
                  </h2>
                  <p className="max-w-3xl text-xs leading-5 text-slate-400 md:text-sm">
                    Each reviewer session receives its own MySQL database, seeded users, and a one-hour
                    lifetime. Existing product screens stay unchanged after sign-in.
                  </p>
                </div>
                <div className="grid grid-cols-3 gap-2 text-center sm:w-[260px]">
                  {[
                    { label: "Roles", value: "3" },
                    { label: "Workspace", value: "Isolated" },
                    { label: "TTL", value: "1h" },
                  ].map((item) => (
                    <div key={item.label} className="rounded-xl border border-white/10 bg-[rgba(7,15,27,0.62)] px-2 py-2">
                      <p className="text-sm font-semibold text-white md:text-base">{item.value}</p>
                      <p className="text-[9px] uppercase tracking-[0.12em] text-slate-500">{item.label}</p>
                    </div>
                  ))}
                </div>
              </CardContent>
            </Card>
            <div className="grid gap-2 md:grid-cols-3">
              {[
                {
                  icon: ShieldCheck,
                  label: "Verification",
                  text: "Cloudflare Turnstile must pass before provisioning begins.",
                },
                {
                  icon: LoaderCircle,
                  label: "Isolation",
                  text: "Provisioning creates a fresh reviewer database and seed set.",
                },
                {
                  icon: Clock3,
                  label: "TTL",
                  text: "Each reviewer session expires automatically after one hour.",
                },
              ].map((item) => {
                const Icon = item.icon;

                return (
                  <Card key={item.label} className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                    <CardContent className="flex items-start gap-2.5 px-2.5 py-2.5 md:gap-3 md:px-4 md:py-4">
                      <Icon className="mt-0.5 h-4 w-4 shrink-0 text-slate-300 md:h-5 md:w-5" />
                      <div className="min-w-0 space-y-0.5">
                        <p className="text-xs font-medium text-white md:text-sm">{item.label}</p>
                        <p className="text-xs text-slate-400 md:text-sm">{item.text}</p>
                      </div>
                    </CardContent>
                  </Card>
                );
              })}
            </div>
            <div className="grid gap-4 xl:grid-cols-[1.1fr_0.9fr]">
              <Card className="border-white/10 bg-[var(--panel-soft)]">
                <CardHeader className="px-4 pb-0">
                  <CardDescription>Provisioning</CardDescription>
                  <CardTitle className="text-lg text-white md:text-xl">Reviewer Session</CardTitle>
                </CardHeader>
                <CardContent className="space-y-3 px-4 py-4">
                  <div className="flex flex-wrap items-center gap-2">
                    <span
                      className={cn(
                        "inline-flex items-center rounded-full px-2.5 py-1 text-[10px] font-medium uppercase tracking-[0.14em]",
                        getStatusTone(effectiveStage) === "success"
                          ? "bg-[color:rgba(66,185,131,0.16)] text-[var(--success)]"
                          : getStatusTone(effectiveStage) === "danger"
                            ? "bg-[color:rgba(238,109,94,0.16)] text-[var(--danger)]"
                            : getStatusTone(effectiveStage) === "accent"
                              ? "bg-[color:rgba(26,105,255,0.16)] text-[var(--accent-soft)]"
                              : "bg-white/8 text-[var(--muted-foreground)]"
                      )}
                    >
                      {getStatusLabel(effectiveStage)}
                    </span>
                    {reviewerReady ? (
                      <span className="text-[10px] text-slate-400">Expires {expiresAt}</span>
                    ) : null}
                  </div>

                  <p className="text-xs text-slate-400 md:text-sm">
                    {reviewerExpired
                      ? "This reviewer session has expired. Start a fresh one to continue."
                      : getStatusDescription(effectiveStage)}
                  </p>

                  {turnstileSiteKey && canProvisionNewSession ? (
                    <div className="space-y-3">
                      <div className="flex justify-center">
                        <div className="w-full max-w-[300px] rounded-xl border border-white/10 bg-[rgba(7,15,27,0.86)] shadow-inner shadow-black/30 ring-1 ring-white/5">
                          <div
                            ref={hostRef}
                            className="mx-auto h-[65px] w-[300px] max-w-full overflow-visible rounded-lg"
                          />
                        </div>
                      </div>
                      <div className="flex flex-wrap justify-center gap-2">
                        <Button
                          type="button"
                          disabled={!canStartProvisioning}
                          onClick={startProvisioning}
                        >
                          {provisioningLoading
                            ? "Verifying..."
                            : sessionState && (reviewerExpired || sessionState.stage === "failed")
                              ? "Start a fresh reviewer session"
                              : "Start reviewer session"}
                          <ArrowRight className="h-4 w-4" />
                        </Button>
                      </div>
                    </div>
                  ) : reviewerProvisioning ? (
                    <Card className="border-[rgba(59,179,255,0.22)] bg-[rgba(7,15,27,0.62)]" size="sm">
                      <CardContent className="space-y-3 px-3 py-3 md:px-4 md:py-4">
                        <div className="flex items-start gap-3">
                          <LoaderCircle className="mt-0.5 h-4 w-4 shrink-0 animate-spin text-[var(--accent-soft)] md:h-5 md:w-5" />
                          <div className="min-w-0 space-y-1">
                            <p className="text-xs font-medium text-white md:text-sm">
                              Reviewer workspace is being prepared
                            </p>
                            <p className="text-xs text-slate-400 md:text-sm">
                              Keep this page open. Credentials will appear here when provisioning is complete.
                            </p>
                          </div>
                        </div>
                        <div className="h-2 overflow-hidden rounded-full bg-white/10">
                          <div
                            className="h-full rounded-full bg-[linear-gradient(90deg,#1a69ff,#3bb3ff)] shadow-[0_0_16px_rgba(59,179,255,0.34)] transition-all duration-500"
                            style={{ width: `${provisioningProgress}%` }}
                          />
                        </div>
                        <div className="grid gap-2 sm:grid-cols-4">
                          {provisioningStages.map((stage) => {
                            const stageIndex = provisioningStages.indexOf(stage);
                            const currentIndex = provisioningStages.indexOf(effectiveStage);
                            const isComplete = currentIndex >= stageIndex;
                            const isCurrent = effectiveStage === stage;

                            return (
                              <div
                                key={stage}
                                className={cn(
                                  "rounded-lg border px-2 py-2 text-[10px] font-medium uppercase tracking-[0.12em]",
                                  isCurrent
                                    ? "border-[rgba(59,179,255,0.42)] bg-[rgba(18,86,215,0.18)] text-blue-100"
                                    : isComplete
                                      ? "border-[rgba(66,185,131,0.28)] bg-[rgba(66,185,131,0.10)] text-[var(--success)]"
                                      : "border-white/10 bg-white/[0.03] text-slate-500"
                                )}
                              >
                                {getStatusLabel(stage)}
                              </div>
                            );
                          })}
                        </div>
                      </CardContent>
                    </Card>
                  ) : hasUsableSession ? (
                    <Card className="border-white/10 bg-[var(--panel-soft)]" size="sm">
                      <CardContent className="px-3 py-3 text-xs text-slate-400 md:px-4 md:py-4 md:text-sm">
                        This browser already has an active reviewer session. Keep using the generated
                        credentials below until the session expires.
                      </CardContent>
                    </Card>
                  ) : (
                    <Card className="border-red-500/20 bg-red-950/40" size="sm">
                      <CardContent className="px-3 py-3 text-xs text-red-200 md:px-4 md:py-4 md:text-sm">
                        Turnstile is not configured for this UI environment yet.
                      </CardContent>
                    </Card>
                  )}

                  {provisioningError ? (
                    <div className="rounded-xl border border-[color:rgba(238,109,94,0.26)] bg-[color:rgba(34,13,15,0.86)] px-3 py-2.5 text-xs text-[var(--danger)] md:px-4 md:py-3 md:text-sm">
                      {provisioningError}
                    </div>
                  ) : null}

                  {showSessionRestoreMessage ? (
                    <p className="text-xs text-slate-400 md:text-sm">Updating reviewer session status...</p>
                  ) : null}
                </CardContent>
              </Card>

              <Card className="border-white/10 bg-[var(--panel-soft)]">
                <CardHeader className="px-4 pb-0">
                  <CardDescription>Access</CardDescription>
                  <CardTitle className="text-lg text-white md:text-xl">Enter Workspace</CardTitle>
                </CardHeader>
                <CardContent className="space-y-3 px-4 py-4">
                  <form className="space-y-3" onSubmit={onLogin}>
                    <Field label="Email">
                      <Input
                        id="email"
                        type="email"
                        placeholder="Enter your email"
                        value={email}
                        onChange={(event) => setEmail(event.target.value)}
                        required
                      />
                    </Field>
                    <Field label="Password">
                      <Input
                        id="password"
                        type="password"
                        placeholder="Enter your password"
                        value={password}
                        onChange={(event) => setPassword(event.target.value)}
                        required
                      />
                    </Field>

                    <Card className="border-white/10 bg-[var(--panel-soft-strong)]" size="sm">
                      <CardContent className="px-3 py-2.5 text-xs text-slate-400 md:px-4 md:py-3 md:text-sm">
                        {reviewerReady
                          ? "Use one of the generated reviewer accounts above. The login request will be routed to that isolated database automatically."
                          : reviewerExpired
                            ? "This reviewer session has expired. Start a fresh reviewer session to get a new isolated workspace."
                            : "If you already have seeded credentials for the default environment, you can still sign in directly here."}
                      </CardContent>
                    </Card>

                    {loginError ? (
                      <div className="rounded-xl border border-[color:rgba(238,109,94,0.26)] bg-[color:rgba(34,13,15,0.86)] px-3 py-2.5 text-xs text-[var(--danger)] md:px-4 md:py-3 md:text-sm">
                        {loginError}
                      </div>
                    ) : null}
                    <Button
                      className="w-full"
                      type="submit"
                      disabled={loginLoading || reviewerExpired || reviewerProvisioning}
                    >
                      {loginLoading
                        ? "Signing in..."
                        : reviewerProvisioning
                          ? "Waiting for reviewer workspace..."
                          : reviewerReady
                            ? "Enter reviewer workspace"
                            : reviewerExpired
                              ? "Session expired"
                            : "Open workspace"}
                      <ArrowRight className="h-4 w-4" />
                    </Button>
                  </form>
                </CardContent>
              </Card>
            </div>

            {reviewerReady ? (
              <Card className="border-white/10 bg-[var(--panel-soft)]">
                <CardHeader className="px-4 pb-0">
                  <CardDescription>Generated Credentials</CardDescription>
                  <CardTitle className="text-lg text-white md:text-xl">Quick Access Accounts</CardTitle>
                </CardHeader>
                <CardContent className="grid gap-2.5 px-4 py-4 md:grid-cols-3">
                  {[
                    {
                      email: sessionState.credentials.adminEmail,
                      label: "Admin",
                      password: sessionState.credentials.adminPassword,
                    },
                    {
                      email: sessionState.credentials.managerEmail,
                      label: "Manager",
                      password: sessionState.credentials.managerPassword,
                    },
                    {
                      email: sessionState.credentials.salesRepEmail,
                      label: "Sales rep",
                      password: sessionState.credentials.salesRepPassword,
                    },
                  ].map((account) => (
                    <Card key={account.label} className="border-white/10 bg-[var(--panel-soft-strong)]" size="sm">
                      <CardContent className="space-y-2.5 px-3 py-3 md:px-4 md:py-4">
                        <div className="flex items-center justify-between gap-3">
                          <p className="text-xs font-medium text-white md:text-sm">{account.label}</p>
                          <Button
                            type="button"
                            size="sm"
                            variant="outline"
                            onClick={() => useCredentials(account.email, account.password)}
                          >
                            Use
                          </Button>
                        </div>
                        <div className="space-y-2.5 text-sm">
                          <div className="credential-field rounded-xl border border-white/10 px-3 py-2.5">
                            <p className="mb-1 text-[10px] uppercase tracking-[0.14em] text-[var(--muted-foreground)]">
                              Email
                            </p>
                            <div className="flex min-w-0 items-center justify-between gap-3">
                              <span className="min-w-0 truncate text-white">{account.email}</span>
                              <Button
                                type="button"
                                size="sm"
                                className="shrink-0"
                                variant="ghost"
                                onClick={() => copyValue(account.email, `${account.label} email`)}
                              >
                                <ClipboardCopy className="h-4 w-4" />
                              </Button>
                            </div>
                          </div>
                          <div className="credential-field rounded-xl border border-white/10 px-3 py-2.5">
                            <p className="mb-1 text-[10px] uppercase tracking-[0.14em] text-[var(--muted-foreground)]">
                              Password
                            </p>
                            <div className="flex min-w-0 items-center justify-between gap-3">
                              <span className="min-w-0 truncate text-white">{account.password}</span>
                              <Button
                                type="button"
                                size="sm"
                                className="shrink-0"
                                variant="ghost"
                                onClick={() => copyValue(account.password, `${account.label} password`)}
                              >
                                <ClipboardCopy className="h-4 w-4" />
                              </Button>
                            </div>
                          </div>
                        </div>
                      </CardContent>
                    </Card>
                  ))}
                </CardContent>
              </Card>
            ) : null}
          </CardContent>
        </Card>
      </div>
    </main>
  );
}
