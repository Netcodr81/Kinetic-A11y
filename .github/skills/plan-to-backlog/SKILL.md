---
name: plan-to-backlog
description: Convert an approved implementation plan into a structured Feature → User Story → Task backlog for human review and manual Azure DevOps import.
---

# Plan to Backlog

## Goal

Turn an approved plan into an actionable, traceable backlog. Do not publish to Azure DevOps.

## Inputs

Use the approved plan and available project conventions. If the plan is not approved, identify that and ask whether to proceed with a draft decomposition.

## Process

1. Extract goals, scope, constraints, dependencies, risks, and acceptance outcomes.
2. Build a requirement inventory. Assign stable **draft** identifiers such as `REQ-01`, `F-01`, `US-01`, and `T-01`; these are not Azure DevOps IDs.
3. Group related requirements into Features.
4. Write user stories with a clear user/business outcome.
5. Add acceptance criteria in testable Given/When/Then or equivalent form.
6. Decompose stories into implementation tasks with concrete deliverables.
7. Capture dependencies, assumptions, unresolved questions, and out-of-scope items.
8. Keep each item small enough to estimate and complete independently where practical.
9. Preserve traceability from source requirement → Feature → Story → Task → test case.

## Required output

Produce:
- Feature list
- User stories with parent Feature, description, acceptance criteria, and draft ID
- Tasks with parent User Story, task description, and draft ID
- Dependency list
- Assumptions and questions
- Requirement-to-backlog traceability matrix

Do not invent assignees, estimates, priority, sprint/iteration, dates, Area Path, or actual ADO IDs. Mark missing project-specific fields as `TBD`.

## Templates
Use the following templates for each work item type. Adjust field names to match the user's Azure DevOps process if needed.
## Feature Template

### Feature: [Capability]

### Business Problem / Opportunity
What problem are we solving?

### Desired Outcome
What changes for users or the organization?

### Scope
#### In scope
- ...

#### Out of scope
- ...

### Stakeholders
- Business owner:
- Technical owner:

### Success Measures
- ...

### Dependencies / Risks
- ...

### Child work items
- Stories:


## User Story Template
### User Story: [Short title]

#### Business Context
Why is this needed?

#### User Story
As a [user/persona],
I want [capability],
so that [benefit].

#### Acceptance Criteria
- Given [context], when [action], then [expected outcome].
- Given [context], when [action], then [expected outcome].

#### Technical Considerations
- Affected application or service:
- Dependencies:
- Security/privacy:
- Accessibility:
- Performance:
- Data or migration impact:

#### Validation
- Automated tests:
- Manual validation:
- UAT required?:

#### Definition of Ready
- [ ] Outcome understood.
- [ ] Acceptance criteria testable.
- [ ] Dependencies identified.
- [ ] Priority assigned.
- [ ] Work reasonably sized.


## Azure DevOps conventions

Use generic fields unless the user provides their Azure DevOps process/template. Typical field mappings:
- Feature: `Work Item Type`, `Title`, `Description`, `Acceptance Criteria` if supported, `Tags`
- User Story: `Work Item Type`, `Title`, `Description`, `Acceptance Criteria`, `Tags`
- Task: `Work Item Type`, `Title`, `Description`, `Tags`, and `Original Estimate` only when provided

Do not assume the process uses the exact work item type names `Feature`, `User Story`, or `Task`; flag process differences for user confirmation.

## Quality

- Avoid vague stories such as “As a developer, I want the system to work.”
- Acceptance criteria must be observable and verifiable.
- Tasks should describe work and deliverables, not duplicate story criteria.
- Do not omit error handling, accessibility, security, data migration, observability, or operational requirements when the plan calls for them.
