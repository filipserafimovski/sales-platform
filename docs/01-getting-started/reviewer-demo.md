# Reviewer Demo

This guide explains how the public reviewer flow works and what a reviewer should expect when using the live deployment.

The key point is that reviewers do not share a static demo database. Each public reviewer session provisions its own short-lived environment.

This flow is intentionally demo-only infrastructure. It is optimized for short-lived reviewer access to a portfolio deployment, not for production customer onboarding, billing-grade tenant lifecycle management, or long-term credential management.

## Public Flow

1. Open the public landing page.
2. Pass the Cloudflare Turnstile check.
3. Click `Start reviewer session`.
4. Wait for the reviewer session to move through provisioning and become ready.
5. Copy one of the generated credentials.
6. Sign in before the session TTL expires.

The public reviewer flow does not rely on fixed shared demo credentials. Each reviewer session provisions its own isolated MySQL database and its own generated admin, manager, and sales rep accounts.

## What Reviewers See

Once the session is ready, the page shows:

- A compact SaaS-style login/reviewer workspace entry point
- Admin credentials
- Manager credentials
- Sales rep credentials
- Copy actions for each email and password
- A TTL notice with the session expiry time

If the page reloads during the active window, the browser reconnects to the same reviewer session automatically.

## TTL And Cleanup

The intended production behavior is:

- one reviewer session lasts for 1 hour
- expired reviewer databases are cleaned up automatically
- expired reviewer session state is removed automatically
- tenant-scoped Redis keys are deleted during cleanup

The local reviewer verification setup may use a much shorter TTL, for example 5 minutes, to make expiry and cleanup easier to test.

Cleanup runs as a recurring background job every 5 minutes. That means a session can be expired before its database disappears, depending on where you are inside that cleanup window.

## Reviewer Verification Checklist

Use this on the public reviewer deployment:

1. Provision a reviewer session and wait for `Ready`.
2. Sign in with the generated admin account.
3. Create or update a clearly identifiable record.
4. Convert a won lead into an order, add an order item, lock the order, and verify line-item mutation is blocked until an owner/admin unlocks it.
5. Delete one order item or bulk-clear order items on an unlocked order and confirm the order total refreshes.
6. Reload the public landing page and confirm the same reviewer session is restored while still active.
7. Sign out and confirm the reviewer credentials remain available while the reviewer session is still active.
8. Let the session expire and confirm the old credentials are no longer usable.
9. Start a fresh reviewer session and confirm a new tenant database and new generated credentials are issued.

## Operational Notes

- The base seeded `sales_platform` database still exists for development and operational use.
- Reviewer isolation is provided by routing the reviewer session to a separate tenant database.
- Public reviewers should use the generated credentials shown by the landing page, not any base seeded credentials that may exist in the default database.
- Generated reviewer credentials are displayed for convenience during the active demo window. A production version should replace this with a proper invitation, reset, or identity-provider flow.
