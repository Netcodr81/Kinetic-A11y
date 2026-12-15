---
name: backlog-quality-review
description: Review generated Features, Stories, Tasks, and QA cases for completeness and import readiness before manual import.
---

# Backlog Quality Review

## Review areas

1. **Plan coverage** — every in-scope requirement is represented or explicitly deferred.
2. **Hierarchy** — Feature → User Story → Task relationships are clear.
3. **Story quality** — user/business value, appropriate scope, testable acceptance criteria.
4. **Task quality** — actionable, concrete, and linked to a story.
5. **Traceability** — requirements, stories, acceptance criteria, and test cases link consistently.
6. **QA coverage** — positive, negative, edge, and relevant nonfunctional cases included.
7. **Import readiness** — titles, descriptions, work item type names, parent references, and required fields are consistent with the user-provided process.
8. **No unsupported assumptions** — estimates, dates, owners, priority, and process-specific fields are not fabricated.

## Findings

Classify each finding:
- **Blocker**: prevents reliable implementation, testing, or manual import.
- **Major**: substantial gap or ambiguity.
- **Minor**: improvement that does not block.
- **Question**: needs user/product/QA confirmation.

For each finding include item ID, issue, impact, and recommended correction.

## Final summary

Report:
- Requirements covered / uncovered
- Story and task counts
- Test case counts and coverage gaps
- Blockers and questions
- Whether the package is ready for human review/import

Do not publish or modify Azure DevOps.
