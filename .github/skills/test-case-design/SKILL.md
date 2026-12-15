---
name: test-case-design
description: Generate QA-ready test cases linked to backlog stories and acceptance criteria for human handoff.
---

# Test Case Design

## Goal

Create a practical test handoff from the backlog. Test cases are drafts and are not uploaded to Azure DevOps or marked as executed.

## Inputs

Use the Feature/User Story/Task backlog, acceptance criteria, requirements, and project testing conventions.

## Method

1. Map each acceptance criterion to one or more test cases.
2. Cover happy paths, negative paths, boundaries, validation, and error handling as applicable.
3. Consider accessibility, security, compatibility, integration, and regression testing when relevant to the feature.
4. Identify test data, environment, and setup needs.
5. Avoid duplicate cases; combine steps only when they remain understandable.
6. Mark ambiguities or missing expected behavior as questions rather than inventing behavior.

## Test case format

Each case should include:
- Draft Test Case ID (e.g. `TC-US-01-AC-02-01`)
- Title
- Related Feature / User Story draft ID
- Acceptance Criterion reference
- Test type (functional, negative, boundary, accessibility, security, integration, regression, etc.)
- Priority / importance (only assign if project rules define it; otherwise `TBD`)
- Preconditions
- Test data
- Numbered steps
- Expected result for each step or at least the final outcome
- Automation candidate (Yes/No/Maybe) and rationale
- Notes / dependencies

## Tester handoff

Provide a concise execution-ready section:
- Environment assumptions
- Test data/setup required
- Known gaps and questions
- Suggested execution order
- Requirements or acceptance criteria with no test coverage

## Automation guidance

When applicable to a .NET/Blazor project, distinguish:
- Unit tests (e.g. xUnit or NUnit)
- Component tests (e.g. bUnit)
- Browser/E2E tests (e.g. Playwright)
- Accessibility checks (e.g. axe-core plus manual keyboard/screen-reader testing)

Do not claim tests were implemented, run, or passed unless evidence is supplied.
