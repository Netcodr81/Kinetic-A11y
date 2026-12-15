# ADR-0001: Virtual screen-reader testing

- **Status:** Accepted
- **Date:** 2026-03-19

## Context

Kinetic-A11y needs repeatable screen-reader-oriented evidence alongside axe checks. The first release must run unattended in a headless server process and must not imply WCAG conformance.

`@guidepup/playwright` depends on a real screen reader and an interactive desktop session. Those requirements do not fit an unattended IIS application pool. Guidepup Virtual Screen Reader simulates spoken output from browser DOM and can run headlessly, but it does not reproduce NVDA, VoiceOver, or Orca.

## Decision

- Use `@guidepup/virtual-screen-reader` with a separate Node.js Playwright process.
- Keep VSR results, status, and score separate from axe. Include VSR as a distinct enabled category in the combined score.
- Subtract five points per distinct failed WCAG criterion, with a minimum score of zero. Manual-review and unavailable checks are not passes.
- Persist jobs and results in the discovery database. Use leases, bounded retries, cancellation, and restricted artifacts outside `wwwroot`.
- Keep VSR disabled by default. Require operator enablement and the user's per-run opt-in.
- Pin and verify the installed Node package versions against configuration. Install production Node dependencies into publish output and install the matching Playwright Chromium browser for the application identity.
- Treat artifacts as sensitive operational data. Expose only known artifact kinds through run-scoped endpoints.
- Keep scale-out deployment conditional on shared durable database and artifact storage. The default SQLite database and local artifact directory are single-instance defaults.

## Consequences

Virtual checks provide simulated transcripts and a small set of deterministic page-name checks. Generic DOM traversal does not verify actual assistive-technology behavior, complete keyboard workflows, or all WCAG criteria. Manual review remains required, and no score establishes conformance.

The Node worker adds Node.js, pinned npm dependencies, and a Playwright Chromium installation to deployment. Browser binaries must be available to the identity that runs the app. Artifacts can contain page content and require access controls, retention decisions, backups, and deletion handling.

Host-specific critical-flow suites are not included because no target site or user flow was supplied. Add repository-maintained suites with explicit hostname and criterion mappings before claiming critical-flow coverage.

## Alternatives considered

- **Real NVDA with `@guidepup/playwright`:** Rejected for the first release because it needs an interactive Windows session and installed screen reader.
- **Reuse axe's active browser page:** Rejected because page/session ownership differs and VSR can interfere with other scans. A separate bounded process isolates failures and cancellation.
- **Merge VSR failures into axe score:** Rejected because the evidence sources and coverage differ; a single score would obscure that distinction.
- **Claim full automated WCAG coverage:** Rejected because many criteria need human evaluation and user testing.

## Follow-up

Add site-specific critical-flow specs only when their URLs, expected workflows, and ownership are defined. Evaluate a shared database and artifact-store adapter before enabling multi-instance deployment.
