import {
  ArrowRight,
  CheckCircle2,
  ClipboardCopy,
  Clock3,
  LoaderCircle,
  ShieldCheck,
} from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
import { Button, Card, CardContent, CardDescription, CardHeader, CardTitle, Input, Label } from "./ui";
import { createApi } from "../lib/api";
import { cn, decodeJwt, normalizeRole } from "../lib/utils";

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

export function PublicAccessPage({ context }) {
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
  const hasActiveSession = Boolean(sessionState && !reviewerExpired && sessionState.stage !== "failed");
  const canProvisionNewSession = !hasActiveSession;
  const canStartProvisioning = Boolean(
    turnstileSiteKey
      && turnstileReady
      && turnstileToken
      && !provisioningLoading
      && !loadingSession
      && !hasActiveSession
  );
  const showSessionRestoreMessage = loadingSession && !reviewerReady && effectiveStage === "restoring";
  return (
    <main className="app-shell flex min-h-screen items-center justify-center">
      <div className="grid w-full max-w-7xl gap-6 xl:grid-cols-[1.2fr_0.8fr]">
        <Card className="overflow-hidden">
          <CardContent className="relative p-8 md:p-12">
            <div className="absolute inset-x-0 top-0 h-44 bg-[radial-gradient(circle_at_top_left,rgba(26,105,255,0.25),transparent_60%)]" />
            <div className="relative space-y-10">
              <div className="space-y-4">
                <p className="text-[11px] uppercase tracking-[0.28em] text-[var(--muted-foreground)]">
                  Reviewer Access
                </p>
                <h1 className="max-w-3xl font-['Iowan_Old_Style','Georgia',serif] text-5xl font-semibold leading-none text-white">
                  Provision an isolated workspace, inspect the seeded accounts, then sign in.
                </h1>
                <p className="max-w-3xl text-base text-[var(--muted-foreground)]">
                  Each reviewer session receives its own MySQL database, seeded users, and a
                  one-hour lifetime. Existing product screens stay unchanged after sign-in.
                </p>
              </div>
              <div className="grid gap-4 md:grid-cols-3">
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
                    <div
                      key={item.label}
                      className="rounded-[24px] border border-white/8 bg-white/[0.03] p-5"
                    >
                      <Icon className="mb-3 h-5 w-5 text-[var(--accent-soft)]" />
                      <p className="mb-2 text-sm font-semibold text-white">{item.label}</p>
                      <p className="text-sm text-[var(--muted-foreground)]">{item.text}</p>
                    </div>
                  );
                })}
              </div>
              <Card className="border-white/8 bg-white/[0.03] shadow-none">
                <CardHeader>
                  <CardDescription>Provisioning</CardDescription>
                  <CardTitle>Reviewer Session</CardTitle>
                </CardHeader>
                <CardContent className="space-y-5">
                  <div className="flex flex-wrap items-center gap-3">
                    <span
                      className={cn(
                        "inline-flex items-center rounded-full px-3 py-1 text-xs font-medium uppercase tracking-[0.16em]",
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
                  </div>

                  <p className="text-sm text-[var(--muted-foreground)]">
                    {reviewerExpired
                      ? "This reviewer session has expired. Start a fresh one to continue."
                      : getStatusDescription(effectiveStage)}
                  </p>

                  {turnstileSiteKey && canProvisionNewSession ? (
                    <div className="space-y-3">
                      <div className="overflow-hidden rounded-[22px] border border-dashed border-white/10 bg-[color:rgba(7,15,27,0.82)] px-2 py-3 sm:px-3">
                        <div className="overflow-x-auto">
                          <div
                            ref={hostRef}
                            className="mx-auto flex min-h-[66px] min-w-[300px] justify-center"
                          />
                        </div>
                      </div>
                      <div className="flex flex-wrap gap-3">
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
                  ) : hasActiveSession ? (
                    <div className="rounded-[24px] border border-white/8 bg-white/[0.03] px-4 py-4 text-sm text-[var(--muted-foreground)]">
                      This browser already has an active reviewer session. Keep using the generated
                      credentials below until the session expires.
                    </div>
                  ) : (
                    <div className="rounded-[24px] border border-[color:rgba(238,109,94,0.18)] bg-[color:rgba(34,13,15,0.7)] px-4 py-4 text-sm text-[var(--danger)]">
                      Turnstile is not configured for this UI environment yet.
                    </div>
                  )}

                  {provisioningError ? (
                    <div className="rounded-[24px] border border-[color:rgba(238,109,94,0.26)] bg-[color:rgba(34,13,15,0.86)] px-4 py-3 text-sm text-[var(--danger)]">
                      {provisioningError}
                    </div>
                  ) : null}

                  {showSessionRestoreMessage ? (
                    <p className="text-sm text-[var(--muted-foreground)]">
                      Updating reviewer session status...
                    </p>
                  ) : null}

                  {reviewerReady ? (
                    <div className="space-y-4">
                      <div className="rounded-[24px] border border-[color:rgba(66,185,131,0.22)] bg-[color:rgba(11,31,24,0.92)] px-4 py-4 text-sm text-[var(--success)]">
                        <div className="flex items-center gap-2">
                          <CheckCircle2 className="h-4 w-4" />
                          <span>Ready. This reviewer environment expires at {expiresAt}.</span>
                        </div>
                      </div>
                      <div className="grid min-w-0 gap-3">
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
                          <div
                            key={account.label}
                            className="min-w-0 overflow-hidden rounded-[24px] border border-white/8 bg-white/[0.03] p-4"
                          >
                            <div className="mb-3 flex items-center justify-between gap-3">
                              <p className="text-sm font-semibold text-white">{account.label}</p>
                              <Button
                                type="button"
                                size="sm"
                                variant="outline"
                                onClick={() => useCredentials(account.email, account.password)}
                              >
                                Use
                              </Button>
                            </div>
                            <div className="space-y-3 text-sm">
                              <div className="min-w-0 overflow-hidden rounded-2xl border border-white/8 bg-[color:rgba(7,15,27,0.88)] px-3 py-3">
                                <p className="mb-1 text-[11px] uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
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
                              <div className="min-w-0 overflow-hidden rounded-2xl border border-white/8 bg-[color:rgba(7,15,27,0.88)] px-3 py-3">
                                <p className="mb-1 text-[11px] uppercase tracking-[0.18em] text-[var(--muted-foreground)]">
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
                          </div>
                        ))}
                      </div>
                    </div>
                  ) : null}
                </CardContent>
              </Card>
            </div>
          </CardContent>
        </Card>
        <Card className="overflow-hidden">
          <CardHeader>
            <CardDescription>Access</CardDescription>
            <CardTitle>Enter Workspace</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="space-y-5" onSubmit={onLogin}>
              <div>
                <Label htmlFor="email">Email</Label>
                <Input
                  id="email"
                  type="email"
                  placeholder="Enter your email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  required
                />
              </div>
              <div>
                <Label htmlFor="password">Password</Label>
                <Input
                  id="password"
                  type="password"
                  placeholder="Enter your password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  required
                />
              </div>
              <div className="rounded-[24px] border border-white/8 bg-white/[0.03] px-4 py-4 text-sm text-[var(--muted-foreground)]">
                {reviewerReady
                  ? "Use one of the generated reviewer accounts above. The login request will be routed to that isolated database automatically."
                  : reviewerExpired
                    ? "This reviewer session has expired. Start a fresh reviewer session to get a new isolated workspace."
                  : "If you already have seeded credentials for the default environment, you can still sign in directly here."}
              </div>
              {loginError ? (
                <div className="rounded-2xl border border-[color:rgba(238,109,94,0.26)] bg-[color:rgba(34,13,15,0.86)] px-4 py-3 text-sm text-[var(--danger)]">
                  {loginError}
                </div>
              ) : null}
              <Button className="w-full" type="submit" disabled={loginLoading || reviewerExpired}>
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
    </main>
  );
}
