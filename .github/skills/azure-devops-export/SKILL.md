---
name: azure-devops-export
description: Prepare reviewed backlog items and test cases as human-importable files for Azure DevOps; never upload or publish them.
---

# Azure DevOps Export (Manual Import)

## Non-negotiable boundary

**This skill is export-only.** Do not connect to Azure DevOps, invoke APIs/CLI/MCP/connectors, create or update work items, upload files, or publish test cases. The user performs the import manually.

## Inputs

Use the reviewed Feature → User Story → Task backlog and tester-ready test cases. Ask for the Azure DevOps process/work item type names and required fields only if needed to produce a useful import package. If unknown, use conventional names and clearly flag them for adjustment.

## Produce an import package

Create a folder or files with:

1. `features.csv`
2. `user-stories.csv`
3. `tasks.csv`
4. `test-cases.csv` (QA handoff; not necessarily directly importable as Azure Test Plans test cases)
5. `README-import.md`
6. Optional `backlog.md` for human-readable review and `traceability.csv`

Use UTF-8 CSV with a header row. Quote/escape commas, quotes, and multiline fields correctly. Keep one work item per row.

## CSV field guidance

Use columns suitable for Azure DevOps work item CSV import, subject to the user's process:

**Features**
- `Work Item Type`
- `Title`
- `Description`
- `Tags`
- `Draft ID`

**User Stories**
- `Work Item Type`
- `Title`
- `Description`
- `Acceptance Criteria`
- `Tags`
- `Draft ID`
- `Parent Draft ID`

**Tasks**
- `Work Item Type`
- `Title`
- `Description`
- `Tags`
- `Draft ID`
- `Parent Story Draft ID`

**Test cases**
- `Test Case ID`
- `Title`
- `Related Story Draft ID`
- `Acceptance Criterion ID`
- `Test Type`
- `Preconditions`
- `Test Data`
- `Steps`
- `Expected Result`
- `Automation Candidate`
- `Notes`

Do not treat draft IDs as actual Azure DevOps IDs. Parent draft IDs are a mapping aid for the human import process. If the import mechanism requires actual numeric parent IDs or a different hierarchy-link format, explain that the user may need to import parents first and then link children using the generated Azure DevOps IDs.

## Import README

Include:
- Contents and intended purpose of each file
- Any process-specific fields that need user adjustment
- Recommended parent-first import sequence (Features, Stories, Tasks)
- How to map draft IDs to actual Azure DevOps IDs during import
- Any unsupported or uncertain fields
- Test case handling note: test cases may need to be imported separately through Azure Test Plans or created using the team's test management process
- Explicit statement: **Nothing has been uploaded or created in Azure DevOps.**

## Quality checks before export

- Ensure CSV headers are consistent and documented.
- Check for missing titles, descriptions, acceptance criteria, and parent draft IDs.
- Verify every story points to an existing Feature draft ID and every task to an existing Story draft ID.
- Ensure test cases reference valid story and acceptance criterion IDs.
- Do not fill unknown values with invented data; use `TBD` or blank as appropriate.
- Present file contents or provide actual generated files if file creation is supported.
