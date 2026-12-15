---
name: implementation
description: Execute a scoped CIO AIM coding task using repository-first, vertical-slice practices.
---
# CIO AIM implementation workflow

1. Restate the requested outcome internally and identify the smallest affected feature/module.
2. Inspect repository structure, similar implementations, contracts, domain models, handlers, DI, mappings, and tests. Read applicable path-specific instructions.
3. Identify security, authorization, data-integrity, accessibility, and domain invariants before editing.
4. Prefer extending established patterns; keep module dependencies explicit and avoid unrelated refactoring.
5. Implement the smallest coherent change. Keep commands/queries, validation, domain behavior, persistence, and UI in their established feature boundaries.
6. Add/update tests for changed behavior, including integration or accessibility coverage when warranted.
7. Build affected projects and run relevant tests where practical. Inspect the final diff for accidental changes.
8. Report implementation summary, important decisions/risks, and exact validation outcomes. Never claim an unrun check passed.
