---
applyTo: "**/*.cs"
---

Invoke specialized skills when the user requests the corresponding output:

- Backlog decomposition: `skills/plan-to-backlog/SKILL.md`
- QA test case generation: `skills/test-case-design/SKILL.md`
- Backlog quality review: `skills/backlog-quality-review/SKILL.md`
- Azure DevOps manual-import preparation: `skills/azure-devops-export/SKILL.md`

When the user requests the complete planning-to-backlog workflow, run all applicable skills in sequence after planning is complete. Do not automatically generate backlog or QA artifacts for a technical plan when they were not requested.

Backlog hierarchy: **Feature → User Story → Task**. Maintain stable local identifiers and parent/child references. User stories need testable acceptance criteria. Tasks must be actionable. Test cases should trace to relevant stories and acceptance criteria and include preconditions, steps, and expected results. Identify dependencies, assumptions, and unresolved requirements; do not fabricate missing requirements.

### Absolute Azure DevOps restriction

- Never create, publish, edit, or delete Azure DevOps work items or test cases.
- Never call Azure DevOps APIs, CLI commands, MCP tools, connectors, or other write integrations.
- Never upload generated files to Azure DevOps.
- Generate only local, reviewable artifacts and manual import instructions.
- Never describe generated files as imported or published.
- The user performs all imports manually.

Prefer separate CSV files for Features, User Stories, Tasks, and QA test cases, plus a README describing manual import and relationship mapping. Validate generated files before presenting them.
