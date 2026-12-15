# IIS deployment: virtual screen-reader worker

The virtual screen-reader worker is opt-in. It runs a child Node.js process and headless Chromium. Configure the app pool identity and deployment output before setting `ScreenReader:Enabled=true`.

## Publish output

Install Node.js and npm on the publish/build machine. Publish the web project:

```powershell
dotnet publish src\Kinetic-A11y.Web\Kinetic-A11y.Web.csproj -c Release -o C:\publish\Kinetic-A11y
```

The publish target copies `package.json`, `package-lock.json`, and `screen-reader` files, then runs `npm ci --omit=dev` in the publish directory. Confirm `node_modules\@guidepup\virtual-screen-reader` and `node_modules\@playwright\test` exist before deployment. Keep the lockfile with the application version.

## App pool identity and browser

Install a supported Node.js LTS release on the IIS host. Grant the application-pool identity read/execute access to the published application and write access to the configured artifact directory and SQLite database directory.

Install the exact Playwright Chromium build under the same Windows identity that runs the app. For example, from an elevated or identity-impersonated PowerShell session running as the application-pool identity:

```powershell
$env:PLAYWRIGHT_BROWSERS_PATH = 'D:\Kinetic-A11y\playwright-browsers'
Set-Location 'C:\publish\Kinetic-A11y'
npm exec -- playwright install chromium
```

Set `ScreenReader:BrowserPath` to that same absolute path. The app passes it to the Node process as `PLAYWRIGHT_BROWSERS_PATH`. Use a service-owned, non-public directory. A browser cache created under an administrator's profile is not available automatically to the app-pool identity.

Configure these values through the deployment's approved configuration mechanism:

```text
ScreenReader:Enabled=true
ScreenReader:NodePath=C:\Program Files\nodejs\node.exe
ScreenReader:RunnerPath=screen-reader\runner.mjs
ScreenReader:BrowserPath=D:\Kinetic-A11y\playwright-browsers
ScreenReader:ArtifactDirectory=D:\Kinetic-A11y\screen-reader-artifacts
```

`ExpectedVirtualScreenReaderVersion` and `ExpectedPlaywrightVersion` must match the installed npm dependencies. A mismatch produces an unavailable worker result rather than running with unverified versions. Keep `LeaseSeconds` greater than `ProcessTimeoutSeconds`.

## Storage, access, and retention

`ArtifactDirectory` must be outside `wwwroot`. Restrict access to the app-pool identity and authorized operators. The VSR worker stores only the transcript; it does not capture screenshots, traces, or video. Transcripts can include sensitive page content. Exports and artifact endpoints are not authenticated; do not expose the app to untrusted users or URL submissions. Apply network egress controls because URL validation is not a complete SSRF defense.

The checked-in defaults use SQLite and a local artifact directory. Treat this as a single-instance deployment. Do not enable multiple IIS instances with per-instance SQLite files or local artifact directories: durable job state and evidence would split across instances. Before scale-out, provide a shared transactional database and shared, concurrency-safe artifact storage, then validate leases, cancellation, and cleanup on that topology.

Deleting or restarting a run removes its screen-reader records and artifact directory. Include the artifact root in operational backup and retention policies, and verify deletion behavior with the actual app-pool identity.

## Host verification checklist

- Confirm IIS can start the configured Node executable.
- Run a VSR-enabled scan against an authorized public test page.
- Verify a simulated result and transcript appear in the run view and CSV/JSON exports.
- Confirm the transcript link returns only its run's file and no physical path.
- Cancel an active run; confirm the Node process exits and completed evidence remains.
- Delete the run; confirm database rows and files are removed.
- Recycle the app pool during a job; confirm the lease is recovered and no run remains stuck.
- Verify outbound network restrictions, app-pool write permissions, and the site's privacy/retention requirements.

These deployment checks do not establish WCAG conformance. Test separately with real screen readers and human reviewers.
