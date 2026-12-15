---
applyTo: "**/*.cs"
---

# CIO AIM Domain Instructions

These are business invariants. Do not change them without explicit requirements, repository inspection, and an assessment of existing data/reporting impact.

## Manual accessibility assessments
- Maintain exactly one `ManualTestRecord` per site.
- Update the existing record over time.
- Create a new record only when a new site is added.
- Preserve the one-record-per-site invariant in application logic and, where appropriate, database constraints.

## Accessibility impact mapping
| Impact level | Score |
|---|---:|
| Minor | 1 |
| Moderate | 2 |
| Serious | 3 |
| Critical | 4 |

- Do not independently change impact weights, scoring formulas, thresholds, or configuration behavior.
- Inspect the established scoring implementation and persisted configuration before changing scoring behavior.
- Consider historical comparability and regression effects.

## Document business categories
- Do not keep predefined readonly category lists inside domain entities.
- Use the established `Ardalis.SmartEnum` approach.
- Shared category contracts belong in `CIOAIM.Modules.DataIngestion.Contracts`.
- Persist canonical category values in the database.
- Avoid competing or duplicated category definitions.

## Accessibility history and findings
- Preserve historical snapshots; a new snapshot must not overwrite prior history.
- Maintain traceability between findings, source systems, sites, and processing operations.
- Inspect existing deduplication, fingerprinting, and matching rules before changing them.
- Consider how changes affect trend reporting, agency/site dashboards, and historical score comparability.
- Do not treat an external system's identifier or payload as inherently stable or trustworthy.

## Document processing and scoring
- Preserve established ingestion, classification, analysis, and scoring contracts.
- Inspect the current rubric, rules, configuration, and persisted settings before changing classification or scoring.
- Do not hardcode configuration values that are intended to be stored and managed through the application.
- Ensure processing outcomes and failures remain traceable.
