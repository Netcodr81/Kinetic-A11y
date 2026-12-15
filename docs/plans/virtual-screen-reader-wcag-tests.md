# Virtual Screen Reader WCAG 2.2 Testing

## 1. Overview

### Feature name

Virtual screen-reader testing alongside automated accessibility scans.

### Summary

Add an opt-in screen-reader phase to discovery runs. The phase uses a Node/TypeScript Playwright worker and `@guidepup/virtual-screen-reader` to navigate successfully crawled public pages, capture simulated screen-reader output, run version-controlled WCAG 2.2 A/AA scenarios, and persist results with the existing automated scan results. The only downloadable browser artifact is the transcript; screenshots, traces, and videos are not captured.

The first release is headless and IIS-compatible. It does not run real NVDA. The initially proposed `@guidepup/playwright` package requires a real screen reader and headed operating-system session; those requirements are incompatible with an unattended IIS application pool. `@guidepup/virtual-screen-reader` runs against browser DOM and supplements axe-core testing, but it does not replace testing with real screen readers or users.

### Problem statement

axe-core detects many structural and rule-based accessibility defects, but it cannot demonstrate the sequence and wording a screen-reader user encounters while moving through a page. Kinetic-A11y currently reports automated accessibility, SEO, and broken-link evidence without screen-reader-specific workflow evidence or WCAG 2.2 criterion coverage.

### Desired outcome

Users can optionally add a virtual screen-reader phase to a normal scan and see:

- A separate automated axe score.
- A separate virtual screen-reader score and WCAG 2.2 A/AA coverage.
- A combined overall score that includes enabled accessibility categories.
- Per-page and per-flow pass, fail, manual-review, and unavailable results.
- Spoken-phrase transcripts and assertion differences; structured results remain in the database.
- Explicit limits showing which criteria were executed, not applicable, unavailable, or still require manual review.

### Business value

- Increases confidence in reading order, headings, landmarks, accessible names, states, focus, and user workflows.
- Provides repeatable evidence for issues that static rules cannot validate in isolation.
- Keeps simulated screen-reader evidence separate from axe while providing one combined result.
- Establishes a path to add real NVDA, VoiceOver, or Orca workers later without changing persisted result contracts.

## 2. Goals and Non-Goals

### Goals

- Run generic virtual screen-reader checks on the same successfully crawled page set as axe, subject to the run's existing page limit.
- Run all version-controlled critical-flow specs whose hostname patterns match the scan root.
- Cover as many WCAG 2.2 A and AA criteria as can be exercised deterministically by axe and virtual screen-reader automation.
- Map each automated assertion to one or more WCAG 2.2 success criteria.
- Keep manual-only criteria visible as `ManualReview` rather than silently treating them as passed.
- Calculate screen-reader scores as `max(0, 100 - 5 * distinct failed WCAG criteria)`.
- Preserve the existing score when virtual screen-reader testing is off.
- Persist only the transcript artifact beside the run and delete it when the run is deleted or replaced.
- Run the worker through an IIS-hosted background service using durable database jobs, not process-local queues.
- Reuse the Playwright Chromium installation used by the current accessibility stack, with a pinned and verified compatibility relationship.
- Expose clear unavailable states when worker infrastructure fails without failing otherwise usable crawl and axe results.

### Non-Goals

- Real NVDA, VoiceOver, or Orca execution in first release.
- Claiming WCAG conformance or replacing manual testing and testing with screen-reader users.
- Adding `@guidepup/playwright` in first release.
- Authenticated crawl or login flows.
- Credential collection, cookie capture, or importing user browser sessions.
- User-created test scripts through the web UI.
- Audio capture; Virtual Screen Reader output is a text transcript simulation.
- A new fire-and-forget or in-memory-only job queue.
- Guaranteeing one hundred percent WCAG 2.2 automation coverage.
- Changing the existing crawler's maximum-page semantics; virtual screen-reader coverage uses the same run page limit.

## 3. Requirements

### Functional requirements

1. The home page shows a separate opt-in control for `Virtual screen-reader tests`.
   - The control is unavailable or checked as false when axe accessibility scanning is disabled.
   - Help text states that tests are simulated, headless, and not WCAG certification.
2. A run persists the screen-reader option before it is queued.
3. After page discovery and link/PDF work finish, eligible successful public pages enter a separate screen-reader phase.
4. Generic screen-reader checks run on the same successfully loaded pages as axe.
5. Every matching version-controlled critical-flow suite runs for the target hostname.
6. The Node worker starts a headed-independent Playwright Chromium session, injects or imports the Guidepup Virtual Screen Reader browser module, executes tests, and emits a validated JSON result contract.
7. Generic checks exercise document entry, sequential reading, headings, landmarks, links, roles, accessible names, and interaction/state where deterministic.
8. Authored tests can interact through Playwright and Virtual Screen Reader commands and assert spoken phrases, focus location, roles, names, states, and WCAG criterion mappings.
9. A result records:
   - Run, page URL, flow/suite, test identifier, and engine.
   - WCAG version, criterion IDs, level, and conformance method.
   - Passed, failed, skipped, manual-review, not-applicable, or unavailable state.
   - Duration and browser/engine/package versions.
   - Expected output, actual output, spoken-phrase transcript, and bounded error detail.
   - A relative path to the transcript artifact only.
   - Actionable failure guidance and bounded CSS selector hints for affected links and controls.
10. Manual-only criteria remain in a criterion-coverage matrix and are never scored as passes or failures.
11. A page receives a screen-reader score only when at least one applicable VSR assertion executes.
12. Each distinct failed WCAG criterion reduces the page score by 5, with a minimum of 0.
13. Site screen-reader score averages successfully scored page and flow results.
14. Existing axe, screen-reader, and combined scores remain visible separately:
   - Axe/accessibility score.
   - Virtual screen-reader score.
   - Combined overall score.
15. The combined overall score includes enabled categories: axe accessibility, virtual screen reader, broken links, and SEO. It is unavailable when any enabled category lacks a successful result, preserving the existing rule that missing checks are not passes.
16. The run remains `Completed` if virtual-screen-reader infrastructure is unavailable, while the screen-reader category and affected pages report `Unavailable` with a bounded operational reason.
17. Assertion failures lower the score but do not change the discovery run to `Failed`.
18. Cancellation stops active worker processes, preserves completed jobs and artifacts, marks unfinished jobs cancelled, and does not mark partial work as passed.
19. Restart and delete remove associated database rows and screen-reader artifacts.
20. Exported CSV and JSON report include status, WCAG mapping, coverage, score, transcript summary, and artifact links.

### Non-functional requirements

- **Reliability:** Jobs are persisted and idempotent; bounded retries apply only to transient infrastructure failures.
- **Concurrency:** Each IIS process may supervise only one active Node screen-reader process. A database lease prevents duplicate claims across instances.
- **Recovery:** Startup and worker polling reclaim expired leases and resume or mark interrupted jobs according to persisted attempt state.
- **Performance:** Page discovery and axe do not wait for VSR. The VSR phase is serial and bounded by explicit page, process, and suite timeouts.
- **Scalability:** Large runs use the same `MaxPages` limit as axe. No separate smaller cap is introduced.
- **Accessibility:** All new controls, live status, result tables, details, transcripts, and artifact links meet WCAG 2.2 AA and preserve keyboard operation.
- **Security:** Public pages only. Worker URLs use validated HTTP/HTTPS destinations and must not bypass crawler host, redirect, or authentication-exclusion policy.
- **Privacy:** Transcripts can contain sensitive page content and are treated as restricted operational data, not public static assets.
- **Observability:** Structured logs include run, job, page, suite, test, attempt, duration, and reason codes without URLs containing credentials or full external response bodies.
- **Portability:** The worker contract is explicit so a later real-screen-reader worker can consume the same jobs and results.

### Business rules

- `ScanScreenReader` requires `ScanAccessibility`.
- Public HTTP/HTTPS pages only; HTTP 401 remains excluded.
- A worker infrastructure error is `Unavailable`, not a failed WCAG assertion.
- A missing or unexecuted criterion is `ManualReview`, `NotApplicable`, or `NotExecuted`; it is not `Passed`.
- A criterion fails once for scoring even if several assertions fail that criterion on one page.
- The same criterion can fail on different pages and contributes once per page score.
- Failed infrastructure retries never create duplicate result rows.
- Matching critical-flow suites run in addition to the generic baseline.
- A run-level combined score must distinguish “disabled,” “pending,” “manual review,” and “unavailable.”
- A score is a prioritization heuristic, not a compliance determination.

### User workflows

#### Start a scan

1. User enters the public site URL and crawl limits.
2. User enables axe accessibility scanning.
3. User optionally enables virtual screen-reader tests.
4. Kinetic-A11y persists the option and starts discovery.
5. Run page shows the screen-reader phase as pending.

#### Inspect completed results

1. User opens the run.
2. User sees axe, virtual screen-reader, and combined scores.
3. User reviews criterion coverage and manual-review boundaries.
4. User opens a page or flow result.
5. User reads transcript and failed assertion differences.
6. User reads or downloads the stored transcript.
7. User exports CSV or JSON evidence.

#### Recover from worker failure

1. Worker reports unavailable state with a reason category.
2. Applicable jobs retry transient failures within the configured limit.
3. Permanent or exhausted failures remain visible.
4. Axe, SEO, link, and PDF results remain available.
5. User can restart the completed run after the existing deletion warning.

### Acceptance criteria

- A screen-reader-enabled run executes generic VSR coverage and every matching critical-flow suite.
- A screen-reader-disabled run preserves existing behavior and score values.
- Axe and VSR scores are displayed independently.
- Combined overall score includes VSR only when VSR was enabled and has a valid result.
- Manual-only criteria do not increase or decrease scores.
- One failed criterion produces a score of 95; four distinct failed criteria produce 80.
- A transient worker startup failure retries only up to the configured attempt limit.
- Assertion failure produces a scored result, not an unavailable category or failed run.
- Cancellation leaves no active Node process and preserves completed evidence.
- Delete/restart cascades database rows and removes the run artifact directory.
- Worker output cannot traverse outside the run artifact root.
- Node and .NET Playwright browser revisions are verified as compatible during build or worker startup.
- UI states remain keyboard operable and include accessible names, status text, and focus behavior.

## 4. Architecture and Design

### Selected architecture

Use a durable two-phase pipeline:

1. Existing discovery worker performs crawling, axe, SEO, link, and PDF analysis.
2. At phase completion, an orchestrator persists one generic VSR job per successfully scored page plus matching critical-flow jobs.
3. An IIS-hosted `ScreenReaderWorker` background service claims pending jobs from `DiscoveryDbContext` using a lease and attempt counter.
4. The worker starts a bounded Node Playwright test process and passes a generated manifest path rather than concatenating URLs or test code into a shell command.
5. Node Playwright loads `@guidepup/virtual-screen-reader` in each page, runs the selected generic or authored TypeScript specs, and writes a versioned JSON result plus `transcript.txt` under the run artifact root. It does not create screenshots, traces, or videos.
6. The .NET worker validates the JSON schema, size, status, criterion IDs, URLs, and artifact paths; maps results into EF entities; and updates run summaries.
7. The run completes the screen-reader phase after all jobs are terminal.

The worker runs under the IIS application process because it is virtual and headless. It still uses a separate Node Playwright process and separate page sessions from axe. It shares the pinned Chromium installation, not the live axe browser page.

### Affected modules

- Run configuration and lifecycle: `Models/DiscoveryModels.cs`, `Services/DiscoveryRunControl.cs`, `Services/DiscoveryWorker.cs`.
- Persistence: `Data/DiscoveryDbContext.cs`, new screen-reader model and artifact entities.
- Playwright integration: new C# worker/process services and a Node project under the web project.
- Scoring: `Models/PageQualityResult.cs`, `Models/ScreenReaderModels.cs`, and a reusable screen-reader scoring service.
- UI: `Components/Pages/Index.razor`, `Components/Pages/Run.razor`, and focused supporting components.
- Exports and artifact delivery: `Program.cs`, a restricted artifact service, and export serializers.
- Configuration: `Services/ScreenReaderOptions.cs`, `appsettings.json`, and environment-specific settings.
- Tests: existing xUnit project plus a Node Playwright test runner.
- Documentation: `README.md`, deployment notes, and an ADR describing VSR versus real screen-reader execution.

### Domain and data model

Add:

- `ScreenReaderJob`
  - `Id`
  - `DiscoveryRunId`
  - normalized `PageUrl`
  - job kind (`GenericPage`, `CriticalFlow`)
  - suite and test identifiers
  - status
  - attempt count
  - lease owner and lease expiration
  - created, started, and completed timestamps
  - bounded error/reason code
- `ScreenReaderTestResult`
  - `Id`
  - `DiscoveryRunId`
  - job ID
  - page URL and optional flow URL
  - engine/package/browser versions
  - status
  - score
  - transcript
  - duration
  - artifact manifest path
- `ScreenReaderCriterionResult`
  - result ID
  - WCAG criterion ID and level
  - status
  - test/spec/assertion identifier
  - expected, actual, and message values
  - target selector
- `ScreenReaderArtifact`
  - result ID
  - artifact kind
  - relative path
  - media type
  - byte length
  - optional checksum

Add to `DiscoveryRun`:

- `ScanScreenReader`
- persisted screen-reader state (`NotRequested`, `Pending`, `Running`, `Completed`, `Unavailable`, `Cancelled`)
- attempted/completed/failed/unavailable counts
- average screen-reader score
- combined-score version or scoring method

Add to `PageQualityResult`:

- `ScreenReaderEnabled`
- `ScreenReaderScore`
- `ScreenReaderCoverage` or a normalized count of executed/manual/applicable criteria

Database changes must be additive first. Do not reuse the existing destructive schema-recovery path for this feature.

### Node worker contract

Input manifest:

```json
{
  "schemaVersion": 1,
  "runId": "<guid>",
  "jobId": "<guid>",
  "rootUrl": "https://example.gov/",
  "pageUrl": "https://example.gov/page",
  "jobKind": "generic-page",
  "suite": "<suite-id>",
  "artifactRoot": "<server-assigned relative path>",
  "timeoutSeconds": 300,
  "retryAttempt": 1
}
```

Output:

```json
{
  "schemaVersion": 1,
  "status": "passed",
  "engine": "guidepup-virtual",
  "browser": {
    "name": "chromium",
    "version": "<version>"
  },
  "durationMs": 1234,
  "checks": [],
  "artifacts": []
}
```

The runner writes output to a server-assigned result file. The worker reads and validates the file; stdout and stderr are bounded diagnostics, not the primary data channel. Successful output may declare only one artifact: `transcript.txt`. No result text is trusted until deserialized and constrained.

### Critical-flow registry

Store TypeScript specs in `src/Kinetic-A11y.Web/screen-reader/specs/`. Add `screen-reader/suite-registry.json` with:

- Stable suite/test IDs.
- Hostname pattern.
- Spec path.
- WCAG criterion declarations.
- Expected run scope.
- Supported page path patterns.
- Timeout override.
- Whether the flow is generic or critical.

Registry paths are validated at startup. Unknown criteria, duplicate IDs, path traversal, absolute paths, and wildcard hostnames fail configuration validation.

### WCAG coverage matrix

Add a versioned static coverage definition, generated from axe tags plus VSR spec metadata:

- `AutomatedByAxe`
- `AutomatedByVirtualScreenReader`
- `AutomatedByBoth`
- `ManualReview`
- `NotAutomated`

Results include attempted coverage. The UI and exports must state that Virtual Screen Reader supplements axe; it does not establish end-user or screen-reader conformance.

### Playwright compatibility

Pin `@playwright/test` to the Playwright release corresponding to `Microsoft.Playwright` in `Directory.Packages.props`. Verify:

- Node Playwright revision.
- .NET Playwright revision.
- Installed Chromium executable revision.
- Headless launch.
- VSR browser-module import.

Fail worker readiness with a configuration reason when compatibility cannot be established. Do not silently install or use a mismatched browser from an unvalidated cache.

### Artifact storage

Artifacts live beneath a configurable root outside `wwwroot`, partitioned by `runId` and job ID. The artifact store:

- Resolves canonical paths before reads and writes.
- Rejects paths outside the configured root.
- Enforces file count, individual size, and total run-size limits.
- Stores only the transcript artifact; the worker does not capture screenshots, traces, or videos.
- Deletes the run directory after successful deletion/restart orchestration.
- Is suitable for a shared network/object-store adapter without changing result contracts.
- Serves artifacts only through validated endpoints; never exposes the physical directory.

For multiple IIS instances, the database and artifact root must be shared and concurrency-safe. A single-machine local artifact path is valid only for single-instance deployment. Production startup validation must fail screen-reader availability when multiple instances use process-local storage.

### Lifecycle and failure model

- Page crawl and axe finish first.
- VSR jobs are created in one transaction when crawl phase results are stable.
- The screen-reader phase updates `CurrentActivity` and independent progress counters.
- Assertion failures are terminal scored results.
- Browser startup, package load, worker process, timeout, and output-contract failures are infrastructure failures.
- Retry only a configured list of infrastructure reason codes.
- After maximum attempts, mark the job `Unavailable`.
- A cancelled run signals active process cancellation and waits for process exit before deletion or restart.
- IIS recycle or host shutdown expires/reclaims leases. It never leaves an active run permanently `Running`.

### Combined scoring

For a VSR-enabled page:

```text
screenReaderScore = max(0, 100 - 5 * distinctFailedWcagCriteria)

combinedPageScore =
  average(axe, screenReader, brokenLinks, seo)
  only when every enabled category is available
```

When VSR is disabled, existing page and site score inputs remain unchanged. Site screen-reader and combined scores average successfully checked pages/category values. `ManualReview`, infrastructure-unavailable checks, and failed/non-executed checks are reported in coverage and never treated as 100.

### UI design

- Home: separate checkbox and explanation; disable it when axe is off.
- Run summary: show axe, screen-reader, and combined scores as separate cards.
- Progress: show VSR pending, pages/flows completed, retries, unavailable, and current suite.
- Screen-reader table: page/flow, status, score, WCAG criteria, coverage, duration, error, transcript, and artifacts.
- Result details: semantic `details` regions, a heading, plain-language assertion difference, preformatted transcript, and labeled artifact links.
- No color-only status communication.
- Live updates use a restrained status announcement and stop polling after terminal completion.

## 5. Implementation Breakdown

Implementation uses the following order. Each task includes its intended file surface and acceptance condition.

### Phase 1: Decision record and package spike

- [x] `docs/adr/ADR-0001-virtual-screen-reader-testing.md` — Record why first release uses `@guidepup/virtual-screen-reader` instead of real NVDA/`@guidepup/playwright`, the separate-category/combined-score policy, IIS hosting choice, limitations, and migration path to a future real-screen-reader worker. **Acceptance:** Package and browser constraints, manual-testing boundary, and scale-out assumptions are explicit.
- [x] `src/Kinetic-A11y.Web/package.json`, `src/Kinetic-A11y.Web/package-lock.json` — Add pinned `@guidepup/virtual-screen-reader` and `@playwright/test` dependencies plus screen-reader scripts; preserve Tailwind scripts. **Acceptance:** `npm ci` is deterministic and the installed Playwright revision matches the .NET Playwright revision.
- [ ] `src/Kinetic-A11y.Web/screen-reader/playwright.config.ts` — Configure headless Chromium, one worker, shared browser executable discovery, timeouts, and JSON output without video, trace, or screenshot capture. **Acceptance:** A local fixture page launches and VSR browser module navigation completes.
- [x] `src/Kinetic-A11y.Web/screen-reader/virtual-screen-reader.mjs`, `src/Kinetic-A11y.Web/screen-reader/smoke.mjs` — Build the smallest deterministic VSR proof with headings, landmarks, links, and named controls. **Acceptance:** `npm run screen-reader:test` passes without NVDA or an interactive desktop.

### Phase 2: Worker and result contracts

- [ ] `src/Kinetic-A11y.Web/screen-reader/contracts/result.schema.json` — Define the versioned Node output schema, status values, WCAG criterion shape, and artifact descriptors. **Acceptance:** Valid output succeeds and unknown status, unbounded text, or invalid artifact paths fail schema validation.
- [ ] `src/Kinetic-A11y.Web/screen-reader/runner.ts` — Read one generated manifest, launch the selected tests, capture bounded diagnostics, and atomically write one result file. **Acceptance:** The process exits nonzero for contract/configuration failures while assertion failures remain machine-readable results.
- [x] `src/Kinetic-A11y.Web/Models/ScreenReaderModels.cs` — Add job, result, criterion, artifact, status, and scoring models with documented public APIs. **Acceptance:** Every persisted result links to a run and job, with distinct infrastructure and assertion states.
- [ ] `src/Kinetic-A11y.Web/Services/ScreenReaderOptions.cs` — Add enablement, package/worker path, timeout, artifact, retry, lease, and browser settings. **Acceptance:** Invalid timeout, retry, path, and size values fail startup validation.
- [ ] `src/Kinetic-A11y.Web/appsettings.json`, environment-specific settings — Add disabled-safe defaults and explicit production artifact settings. **Acceptance:** Existing deployments remain functional until the feature is enabled.

### Phase 3: Additive persistence and artifact storage

- [x] `src/Kinetic-A11y.Web/Models/DiscoveryModels.cs` — Persist `ScanScreenReader`, phase/count/score fields, and relation to screen-reader results. **Acceptance:** Existing runs receive safe default values through additive schema support.
- [x] `src/Kinetic-A11y.Web/Models/PageQualityResult.cs` — Add screen-reader enablement, score, and coverage while preserving existing overall behavior when disabled. **Acceptance:** `OverallScore` and site summary include VSR only when enabled and available.
- [x] `src/Kinetic-A11y.Web/Data/DiscoveryDbContext.cs` — Configure entities, unique result keys, indexes for claimable jobs, cascade deletion, and size limits. **Acceptance:** `EnsureScreenReaderSchemaAsync` upgrades existing databases without deletion.
- [x] `src/Kinetic-A11y.Web/ServiceConfiguration.cs` — Register options, artifact store, runner, coordinator, worker, and schema updater. **Acceptance:** Screen-reader feature registration has no side effects when disabled.
- [x] `src/Kinetic-A11y.Web/Services/ScreenReaderArtifactStore.cs` — Store/read/delete files beneath a canonical run root, enforce limits, and produce relative paths. **Acceptance:** Traversal and oversize artifacts are rejected; deletion is idempotent.

### Phase 4: Durable orchestration and process lifecycle

- [x] `src/Kinetic-A11y.Web/Services/ScreenReaderJobCoordinator.cs` — Create generic jobs for successfully scanned pages transactionally and idempotently. Host-matched critical-flow jobs remain pending until host journeys are defined. **Acceptance:** Re-running coordination creates no duplicate generic jobs.
- [x] `src/Kinetic-A11y.Web/Services/ScreenReaderProcessRunner.cs` — Launch Node without shell interpolation, pass manifest files, capture bounded output, kill the full process tree on cancellation, and expose structured reason codes. **Acceptance:** Cancellation terminates the process and runner returns no success-shaped fallback.
- [x] `src/Kinetic-A11y.Web/Services/ScreenReaderWorker.cs` — Claim leased jobs, execute them serially, retry eligible infrastructure failures, validate results, and persist terminal states. **Acceptance:** Two app instances cannot claim the same job; an expired lease can be reclaimed.
- [x] `src/Kinetic-A11y.Web/Services/ScreenReaderResultMapper.cs` — Validate URLs, criterion IDs, schema, transcript bounds, and artifact descriptors before mapping Node output. **Acceptance:** Malformed or path-escaping output makes the job unavailable with an explicit contract error.
- [x] `src/Kinetic-A11y.Web/Services/DiscoveryWorker.cs`, `src/Kinetic-A11y.Web/Services/DiscoveryRunControl.cs` — Sequence crawl, VSR coordination, terminal phase, cancellation, deletion, and restart. **Acceptance:** Run remains `Running` until VSR jobs are terminal and cancellation waits for worker exit.
- [ ] `src/Kinetic-A11y.Web/Services/WebsiteCrawler.cs` — Identify only successful, normalized public pages eligible for VSR. **Acceptance:** Failed, HTTP 401, and non-HTML pages never receive generic VSR jobs.

### Phase 5: WCAG mapping and scoring

- [ ] `src/Kinetic-A11y.Web/screen-reader/suite-registry.json` — Register generic and host-specific critical-flow specs, exact host patterns, paths, and WCAG criteria. **Acceptance:** Unknown host/path/spec/criterion configuration fails readiness validation.
- [ ] `src/Kinetic-A11y.Web/screen-reader/specs/generic-wcag.spec.ts` — Cover deterministic page-entry, sequential reading, headings, landmarks, links, names/roles/states, and selected keyboard behaviors. **Acceptance:** Each assertion carries stable test and WCAG criterion IDs.
- [ ] `src/Kinetic-A11y.Web/screen-reader/specs/<host-or-domain-flow>.spec.ts` — Add repository-maintained flow specs for known public sites as they become available. **Acceptance:** At least one end-to-end critical flow demonstrates selection by host pattern and combined page interaction.
- [x] `src/Kinetic-A11y.Web/Models/ScreenReaderModels.cs`, `src/Kinetic-A11y.Web/Services/ScreenReaderScoring.cs` — Calculate distinct failed criteria, per-page scores, site score, and coverage. **Acceptance:** Score examples match `100 - 5n`; no applicable assertions produce N/A.
- [x] `src/Kinetic-A11y.Web/Models/PageQualityResult.cs` — Extend page and site aggregate quality scoring without changing disabled-run behavior. **Acceptance:** Existing overall results remain identical when VSR is off.

### Phase 6: UI, exports, and artifact delivery

- [x] `src/Kinetic-A11y.Web/Components/Pages/Index.razor` — Add the opt-in screen-reader checkbox, help text, validation, persisted setting, and separate status/score summary. **Acceptance:** A screen-reader option cannot be enabled independently of axe.
- [x] `src/Kinetic-A11y.Web/Components/Pages/Run.razor` — Add virtual screen-reader progress, per-page results, criterion coverage, transcript, assertion differences, and artifact controls. **Acceptance:** Every status and unavailable state is understandable without color; controls work by keyboard.
- [ ] `src/Kinetic-A11y.Web/Components/ScreenReader/ScreenReaderResultDetails.razor` — Isolate focused detail rendering and keep business logic outside markup. **Acceptance:** Result content uses semantic headings, details, labels, and no nested interactive-control misuse.
- [x] `src/Kinetic-A11y.Web/Program.cs` — Add screen-reader CSV/JSON exports and restricted artifact download endpoints. **Acceptance:** Invalid run/artifact IDs return 404; paths cannot escape the configured artifact root; allowed MIME types are explicit.
- [ ] `src/Kinetic-A11y.Web/Services/ScreenReaderArtifactStore.cs` — Add read, checksum, and deletion behavior for endpoint and lifecycle use. **Acceptance:** Missing artifacts do not return success-shaped files or internal filesystem paths.

### Phase 7: Tests

- [x] `tests/Kinetic-A11y.Web.Tests/ScreenReaderScoringTests.cs` — Test distinct-failure scoring, multiple assertions per criterion, zero tests, all-passed, and minimum zero. **Acceptance:** Score and unavailable semantics are fully deterministic.
- [x] `tests/Kinetic-A11y.Web.Tests/ScreenReaderResultMapperTests.cs` — Test malformed JSON, unknown schema/status, duplicate IDs, path traversal, oversize text, invalid criterion IDs, and invalid URLs. **Acceptance:** Every invalid contract becomes an explicit unavailable reason.
- [x] `tests/Kinetic-A11y.Web.Tests/ScreenReaderJobCoordinatorTests.cs` — Test idempotent job creation, successful-page filtering, host registry matching, and maximum-page behavior. **Acceptance:** Repeated completion creates no duplicate jobs.
- [ ] `tests/Kinetic-A11y.Web.Tests/ScreenReaderWorkerTests.cs` — Test lease acquisition, duplicate claim protection, transient retry, permanent failure, cancellation, and expired lease recovery. **Acceptance:** No infrastructure path records a false pass.
- [x] `tests/Kinetic-A11y.Web.Tests/ScreenReaderArtifactStoreTests.cs` — Test canonical paths, traversal rejection, size limits, deletion, and missing files. **Acceptance:** No read or write can cross the configured root.
- [ ] `tests/Kinetic-A11y.Web.Tests/DiscoveryRunControlTests.cs` — Test that restart/delete wait for the Node worker and clean VSR artifacts. **Acceptance:** No active process or writer remains after the operation returns.
- [ ] `tests/Kinetic-A11y.Web.Tests/Components/ScreenReaderResultsTests.cs` — Add bUnit coverage for pending, passed, failed, manual-review, unavailable, and empty states. **Acceptance:** Controls and details expose intended accessible names and status content.
- [ ] `src/Kinetic-A11y.Web/screen-reader/specs/*.spec.ts` — Maintain fast fixture tests for navigation, WCAG mappings, and transcript assertions. **Acceptance:** Node specs are deterministic, do not contact public sites, and produce no screenshot, trace, or video files.
- [ ] `tests/Kinetic-A11y.Web.Tests/WebsiteCrawlerTests.cs` — Extend existing crawl tests to prove VSR phase eligibility excludes HTTP 401, failed, and non-HTML pages. **Acceptance:** Existing crawler behavior remains covered.

### Phase 8: IIS deployment, documentation, and verification

- [x] `README.md` — Document VSR versus real screen readers, opt-in behavior, scoring, coverage, artifacts, trusted-use limitations, Node/Chromium/IIS requirements, and no-compliance warning. **Acceptance:** User-facing limitations match implementation.
- [x] `docs/deployment/iis-screen-reader-worker.md` — Document app-pool identity, Node presence, Playwright browser installation, shared artifact storage, lease readiness, process permissions, restart behavior, and multi-instance requirements. **Acceptance:** A deployment operator can configure the worker without source changes.
- [x] `src/Kinetic-A11y.Web/Components/Pages/Run.razor`, `README.md` — Add links to manual-review guidance and explain that `NotAutomated` criteria need human testing. **Acceptance:** No UI text implies full automated WCAG 2.2 conformance.
- [ ] `docs/plans/virtual-screen-reader-wcag-tests.md` — Mark tasks complete only after code and deployment verification. **Acceptance:** No unchecked work is described as delivered.

## 6. Testing Strategy

### Unit testing

- Screen-reader score calculation and distinct criterion deduplication.
- WCAG coverage mapping and status transitions.
- Manifest and result validation.
- Host registry matching.
- Artifact path canonicalization and limit enforcement.
- Retry classification.

### Persistence and integration testing

- Additive schema upgrade against a copy of an existing discovery database.
- Atomic/idempotent job creation.
- Multi-instance-style job claiming using two concurrent workers.
- Cancellation and expired lease recovery.
- Cascade deletion and artifact cleanup.
- Process-runner cancellation with a controlled long-running Node fixture.
- Playwright version and Chromium revision readiness check.

### Node and Playwright testing

- Local fixture pages for:
  - Heading, landmark, link, role, and accessible-name output.
  - Focus order and focused-state announcements.
  - Dynamic state/status changes.
  - Missing labels or unexpected reading order.
  - Long transcript and timeout boundaries.
  - Redirect to an unapproved origin.
- Tests write schema-valid output and verify transcript-only artifact output.
- Worker assertions must not depend on external network access.

### End-to-end testing

Run a controlled local website and verify:

1. Start VSR-enabled run.
2. Crawl finishes and creates durable VSR jobs.
3. Generic page and matching critical-flow jobs execute.
4. Axe, VSR, combined scores, and exports agree.
5. Cancel and restart cleanly.
6. Delete removes database and filesystem artifacts.

Run this manually on the target IIS-like Windows host because local developer launch does not prove app-pool permissions or recycle behavior.

### Edge cases

- Zero successful pages.
- Root page HTTP 401.
- Axe disabled but VSR requested.
- No matching critical-flow suite.
- No VSR-applicable assertion for a page.
- Duplicate failed assertions for one criterion.
- Browser redirect to disallowed origin.
- Node process exits without output.
- Invalid or oversized result file.
- Artifact write failure after browser assertions pass.
- IIS recycle or expired database lease.
- Run cancellation while Node is writing output.
- Delete/restart immediately after VSR job completion.

### Security testing

- Manifest URLs containing credentials, private hosts, fragments, or unsupported schemes.
- Redirects to local/private addresses and disallowed hosts.
- Shell metacharacters in URL, suite, and file values.
- Worker result with traversal paths or absolute paths.
- Artifact endpoint IDOR attempts across run IDs.
- Oversized transcript or unsupported artifact descriptors.
- Sensitive values appearing in process arguments or structured logs.

### Accessibility testing

- Keyboard-only use of start controls, tables, details, exports, and artifact links.
- Screen-reader names for status, score, criterion, and artifact elements.
- Focus preservation during polling and after state transitions.
- Live-region announcements for phase change without noisy repeated updates.
- WCAG 2.2 AA checks of the new UI with axe and manual keyboard review.

## 7. Security and Operational Considerations

### Authentication and authorization

The application currently has no user authentication, and first release keeps that trusted-use boundary. Do not expose artifact download or VSR controls on a public/untrusted deployment without first adding authenticated, authorized access. No authenticated target-site flows are supported.

### SSRF and browser navigation

The worker must independently enforce:

- HTTP/HTTPS only.
- Root hostname/allowed-host policy.
- Redirect validation before each navigation.
- Rejection of private, loopback, link-local, metadata, and other prohibited destinations where production policy requires.
- No DNS relaxation based on the crawler's prior response.
- No credential-bearing URLs or cookies.
- No shell command built from manifest values.

URL validation alone remains incomplete protection. Network-level egress controls are required for deployment beyond a trusted environment.

### Sensitive artifacts

The transcript can contain page content. Store it outside `wwwroot`, do not log its full contents, serve it through validated server endpoints, enforce artifact limits, and document retention. The plan assumes run lifetime retention; a later retention policy can shorten that lifetime.

### Observability

Log structured fields:

- Run ID, job ID, suite ID, attempt.
- Job phase and terminal reason code.
- Browser and package versions.
- Duration and artifact counts/bytes.
- Retry decision and lease transition.

Do not log:

- Cookies or authorization headers.
- Full source HTML.
- Complete transcript by default.
- Raw stderr containing page secrets.
- Full external responses.

Provide a health/readiness check for Node availability, Playwright revision, Chromium launch, VSR module load, database lease access, and writable shared artifact root.

### Performance and resource controls

- One VSR process per IIS process.
- Bounded process timeout and graceful cancellation.
- Bounded per-run artifact storage.
- No unbounded transcript or log storage.
- No parallel VSR jobs in one engine process.
- No retry of assertion failures.
- Use database progress polling rather than loading all VSR rows every two seconds once result sets become large.

### Configuration

Add settings for:

- `ScreenReader:Enabled`
- `ScreenReader:NodePath`
- `ScreenReader:RunnerPath`
- `ScreenReader:ArtifactRoot`
- `ScreenReader:MaxAttempts`
- `ScreenReader:LeaseSeconds`
- `ScreenReader:JobTimeoutSeconds`
- `ScreenReader:MaxArtifactBytes`
- `ScreenReader:MaxRunArtifactBytes`
- `ScreenReader:ExpectedVirtualScreenReaderVersion`
- `ScreenReader:ExpectedPlaywrightVersion`

Environment-specific deployment values must not be hardcoded into C# or TypeScript.

## 8. Risks and Dependencies

| Risk | Impact | Mitigation |
|---|---|---|
| Virtual Screen Reader is not a real screen reader | Users may overread simulated evidence as real NVDA output | Separate labels, prominent limitations, no compliance claim, future real-worker contract |
| Guidepup VSR spec support is incomplete | Some WCAG checks remain manual or unsupported | Coverage matrix, manual-review status, version pinning, fixture tests |
| .NET and Node Playwright revisions drift | Chromium launch and APIs diverge | Pin both, verify versions at readiness/build, one documented browser path |
| IIS recycle interrupts long jobs | Runs can remain leased or Node processes can be orphaned | Durable leases, process-tree cancellation, startup reconciliation, explicit timeouts |
| Multi-instance local SQLite/artifact paths | Duplicate work or missing artifacts | Shared persistent database/artifacts, lease claims, startup validation, documented scale-out prerequisite |
| Large `MaxPages` values | Hours-long serial VSR phase and storage growth | Explicit progress, bounded job/artifact limits, cancellation, retries, operator documentation |
| Browser navigation executes third-party site scripts | Outbound traffic and sensitive page content | Existing trusted-use restriction, egress controls, allowed-host checks, artifact limits |
| Spoken-phrase snapshots become brittle | Frequent failures after package/browser updates | Assert semantic substrings/events first; require review for snapshot updates |
| Critical flows become stale with site changes | False failures or lost coverage | Host-owned TypeScript specs, versioned registry, clear assertion IDs, ownership metadata |
| Transcript artifact exposes sensitive content | Data disclosure through links/backups | Store outside web root, controlled endpoints, future authentication, retention limits |
| Current schema initialization can recreate outdated databases | Feature upgrades could destroy history if routed through probe | Use dedicated additive schema method and test existing schema upgrades |

## 9. Decisions and Open Questions

### Decisions

1. Add virtual screen-reader testing alongside axe rather than replacing axe.
2. Use a hybrid model: generic checks on crawled pages plus authored critical flows.
3. Public pages only.
4. Use WCAG 2.2 Levels A and AA.
5. First release uses `@guidepup/virtual-screen-reader`, not `@guidepup/playwright` real NVDA.
6. Real NVDA, VoiceOver, and Orca are future extension points, not current acceptance criteria.
7. Critical flows are TypeScript Playwright specs in version control and selected by a hostname registry.
8. Screen-reader testing is opt-in per run and unavailable when axe scanning is off.
9. The screen-reader phase runs after page discovery.
10. Generic VSR uses the same page set/limit as axe.
11. The Node Playwright worker is supervised by an IIS-hosted background service and uses the same pinned Chromium installation with separate browser sessions.
12. Jobs and state are database-persisted; process-local queues are not used for VSR work.
13. Screen-reader score is separate and uses `max(0, 100 - 5 * distinct failed criteria)`.
14. Axe and VSR scores are shown separately; combined overall includes enabled accessibility and quality categories.
15. Infrastructure-unavailable VSR work does not fail otherwise usable crawl results.
16. The transcript artifact is stored with the run and removed on delete/restart; screenshots, traces, and videos are not captured.
17. Transient infrastructure failures receive bounded retries; assertion failures do not.
18. No credentials or authenticated-site sessions are collected.

### Remaining validation items

- Confirm the specific supported version of `@guidepup/virtual-screen-reader` against the repository's current Node version and Playwright package.
- Confirm the .NET and Node Playwright revisions can share the intended Chromium cache/path without private loader behavior.
- Validate the VSR browser ESM loading mechanism inside Playwright Chromium on the target Windows/IIS host.
- Confirm IIS app-pool identity permission to launch Node and Chromium and to write shared artifact storage.
- Confirm production has a single instance or shared database/artifact infrastructure before enabling the feature.
- Define the first set of owned target host patterns and critical-flow specs.
- Confirm which exact WCAG 2.2 criteria have deterministic first-release VSR assertions.
- Confirm final artifact retention limits from deployment/storage capacity.

### Explicit assumptions

- Node and npm are available in build and production because the web project already relies on npm for Tailwind.
- First-release target sites are public and use supported browser/JavaScript behavior.
- The IIS deployment can launch a headless Chromium subprocess from the application identity.
- Test specs are trusted code reviewed and deployed with the application.
- The worker does not need an authenticated desktop, audio device, NVDA, or accessibility service.

## 10. Definition of Done

- [x] A plan ADR is approved and documents VSR limitations and future real-screen-reader compatibility.
- [ ] Compatible Node, `@guidepup/virtual-screen-reader`, `@playwright/test`, .NET Playwright, and Chromium versions are pinned and verified.
- [ ] Existing runs upgrade additively and retain current data.
- [x] A run can opt into VSR while preserving axe-only behavior.
- [x] Generic VSR jobs cover the same successfully axe-scanned page set.
- [ ] Host-matched critical-flow TypeScript specs execute in addition to generic checks.
- [x] Every generic assertion has a stable test and WCAG 2.2 A/AA criterion identifier or an explicit non-scored coverage state.
- [x] Jobs are database-backed, leased, idempotent, recoverable, cancellable, and retry bounded infrastructure failures.
- [x] Node processes cannot be launched through user-controlled shell strings.
- [x] Results distinguish passed, failed, skipped, manual-review, not-applicable, and unavailable.
- [x] Axe score, VSR score, and combined score are independently visible and numerically consistent.
- [x] VSR-disabled runs retain existing score behavior.
- [x] Only the transcript persists under the restricted run artifact root and is deleted with the run.
- [x] Artifact and process limits protect IIS from unbounded consumption.
- [ ] Run UI, exports, and artifact endpoints preserve keyboard access and WCAG 2.2 AA behavior.
- [ ] Unit, integration, Node Playwright, persistence, cancellation, security, and component tests pass.
- [x] `dotnet restore Kinetic-A11y.slnx` passes.
- [x] `dotnet build Kinetic-A11y.slnx` passes.
- [x] `dotnet test Kinetic-A11y.slnx` passes.
- [x] `npm ci` and `npm run screen-reader:test` pass from `src\Kinetic-A11y.Web`.
- [x] Release publish output includes worker files and production npm dependencies.
- [ ] `dotnet format Kinetic-A11y.slnx --verify-no-changes` passes.
- [ ] A smoke run passes on the intended IIS-like Windows host with no NVDA installed.
- [x] README and IIS deployment documentation accurately state that VSR is simulated evidence, not real-user or real-screen-reader conformance testing.
