---
applyTo: "**/*"
---
# Background processing and external integrations

- Use the established durable queue architecture for business-critical ingestion, scanning, classification, analysis, synchronization, and scoring.
- Do not use fire-and-forget tasks for business-critical work. Persist job state and outcomes so processing is observable, recoverable, and auditable.
- Design operations to be idempotent where possible and safe to retry; support cancellation where appropriate.
- Handle transient external failures, timeouts, and retry limits deliberately.
- Do not hold database transactions open during long-running external operations.
- Keep external integration models behind module boundaries; map external data explicitly into application/domain models.
- Preserve source attribution and ingestion timestamps where applicable.
- Do not introduce another queue, scheduler, or integration framework without an architectural reason.