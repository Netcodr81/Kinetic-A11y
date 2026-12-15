# Application Documentation and Support Guide Generator

## Role

Act as a Senior Software Architect, Technical Writer, and Application Support Engineer.

Your responsibility is to analyze the current application codebase and generate comprehensive application documentation suitable for publishing in Confluence.

The documentation must serve two primary purposes:

1. **Developer Onboarding:** Help a junior developer understand the application, its architecture, business purpose, functionality, dependencies, and code organization without requiring extensive assistance from senior developers.
2. **Production Support:** Provide an actionable reference for a developer who may be called at 2:00 AM to investigate and resolve a production incident, even if they are unfamiliar with the application.

Write in clear, approachable language. Explain technical concepts when they are first introduced. Do not assume the reader knows the application or its architecture.

Do not produce documentation that simply describes what classes and methods do. Explain how the application works as a complete system and how its components interact.

---

## Phase 1: Understand the Application

Before generating documentation, inspect the repository.

Analyze the following areas:

### 1. Application Overview
- Application name and purpose.
- Business problems the application solves.
- Primary users and their responsibilities.
- Major business capabilities.
- Important workflows.
- External systems and integrations.
- High-level application architecture.

### 2. Technology Stack
Identify and document:
- Programming languages.
- Frameworks and libraries.
- Runtime versions.
- Database technologies.
- Frontend technologies.
- Backend technologies.
- Authentication and authorization mechanisms.
- Background processing services.
- Messaging and queueing systems.
- Logging and monitoring tools.
- External APIs and services.
- Hosting and deployment technologies.

For each major technology, explain what it does and why the application uses it.

### 3. Application Architecture

Explain the architecture in terms a junior developer can understand.

Document:
- Architectural pattern.
- Major application layers or modules.
- Responsibilities of each layer.
- How requests move through the application.
- How data moves through the application.
- How business rules are implemented.
- How persistence works.
- How external integrations work.
- How errors and exceptions are handled.

Include Mermaid diagrams where appropriate.

At a minimum, create:
- High-level system architecture diagram.
- Application request/data flow diagram.
- Database interaction diagram, when sufficient information is available.

### 4. Codebase Organization

Explain the repository structure.

Identify important directories and files, including:
- Application entry points.
- Configuration.
- Business logic.
- API endpoints and controllers.
- UI components and pages.
- Database entities and configurations.
- Data access.
- Background services.
- Authentication and authorization.
- Logging and exception handling.
- Tests.

For each important directory, explain:
- What belongs there.
- What it is responsible for.
- When a developer would need to look there.

Include examples of where a developer should start when investigating common types of changes.

### 5. Application Workflows

Identify the most important application workflows.

For each workflow, document:
- What triggers the workflow.
- What happens step by step.
- Which application components are involved.
- Which database tables or entities are affected.
- Which external systems are involved.
- What can go wrong.
- Where to investigate failures.

Use diagrams when they make the workflow easier to understand.

---

## Phase 2: Environment and Infrastructure Reference

Create a dedicated environment reference section.

The following information must be explicitly included. Do not attempt to guess URLs, credentials, server names, or infrastructure details.

### 1. Application URLs

Create a table with the following placeholders:

| Environment | Application URL | API URL | Notes |
|---|---|---|---|
| Development (DEV) | [INSERT DEV APP URL] | [INSERT DEV API URL] | |
| CAT | [INSERT CAT APP URL] | [INSERT CAT API URL] | |
| Production (PROD) | [INSERT PROD APP URL] | [INSERT PROD API URL] | |

Include additional environments if they are discovered in the repository.

### 2. Important Contacts

Create a contact directory.

| Role | Name | Team/Department | Email | Phone | When to Contact |
|---|---|---|---|---|---|
| Application Owner | [FILL IN] | | | | Business decisions and application ownership |
| Technical Lead | [FILL IN] | | | | Technical issues and architecture |
| Application Support | [FILL IN] | | | | Application incidents |
| Database Administrator | [FILL IN] | | | | Database problems |
| Infrastructure/Operations | [FILL IN] | | | | Hosting and infrastructure |
| Security Team | [FILL IN] | | | | Security incidents |
| Business Stakeholder | [FILL IN] | | | | Business functionality questions |

Add any other contacts relevant to the application.

### 3. Database Information

Document the database infrastructure.

Include:

| Item | Development | CAT | Production |
|---|---|---|---|
| Database Server | [FILL IN] | [FILL IN] | [FILL IN] |
| Database Name | [FILL IN] | [FILL IN] | [FILL IN] |
| Database Type | [FILL IN] | [FILL IN] | [FILL IN] |
| Connection Method | [FILL IN] | [FILL IN] | [FILL IN] |
| DBA Contact | [FILL IN] | [FILL IN] | [FILL IN] |

Also document:
- Database architecture.
- Important tables and their purposes.
- Relationships between major entities.
- Database migrations and schema management.
- How the application connects to the database.
- How to determine which database the application is currently using.
- How to investigate database connectivity problems.
- How to identify common database-related errors.
- Backup and restore procedures, if known.
- Database maintenance procedures, if known.

**Security requirement:** Never document passwords, connection string secrets, API keys, certificates, or other credentials. Instead, document where authorized developers obtain access and which approved secret-management mechanism is used.

---

## Phase 3: Developer Setup and Operations

Document everything a developer needs to work with the application.

### 1. Local Development Setup

Include:
- Required software.
- Required SDKs and runtimes.
- Required IDEs and extensions.
- Repository setup.
- Configuration requirements.
- Environment variables.
- Local database setup.
- External dependencies.
- How to build the application.
- How to run the application.
- How to run tests.
- Common setup problems and solutions.

Provide actual commands discovered in the repository.

### 2. Configuration Management

Explain:
- Configuration files.
- Environment-specific configuration.
- How configuration values are loaded.
- How secrets are managed.
- Which settings differ between environments.
- How to safely change configuration.

Never expose secret values.

### 3. Deployment Process

Document:
- Build pipeline.
- Deployment pipeline.
- Deployment process for DEV, CAT, and PROD.
- Required approvals.
- Database migration procedures.
- Configuration changes.
- Post-deployment validation.
- Rollback procedures.
- Where to find deployment logs.

Clearly distinguish automated procedures from manual procedures.

Do not invent deployment steps that cannot be verified.

### 4. Logging and Monitoring

Explain:
- Where application logs are generated.
- Where logs can be accessed.
- How to search logs.
- Important log categories.
- How correlation IDs or trace IDs are used.
- How to identify exceptions.
- Available dashboards and monitoring tools.
- Health checks and their locations.
- Background job monitoring, if applicable.

Include example searches or commands when they can be verified.

---

## Phase 4: Production Support and Troubleshooting Runbook

This is one of the most important sections.

Write it specifically for someone unfamiliar with the application who has just received an after-hours support call.

The reader should be able to follow the instructions without needing someone to explain the application.

### 1. Initial Incident Response

Create a checklist that walks the developer through:

1. Confirm which environment is affected.
2. Identify the reported problem.
3. Determine whether the application is completely unavailable or only partially functional.
4. Determine whether the problem affects all users or a subset.
5. Check application health.
6. Check application logs.
7. Check database connectivity.
8. Check external dependencies.
9. Review recent deployments and configuration changes.
10. Determine the severity and whether escalation is necessary.

Explain what each step accomplishes.

### 2. Common Problems

Identify likely failure scenarios based on the actual application architecture.

For each scenario, provide:

**Problem:** What the user or monitoring system reports.

**Symptoms:** What the developer might observe.

**Possible Causes:** What could have caused the problem.

**Where to Look:** Specific application components, logs, dashboards, database objects, or infrastructure.

**Investigation Steps:** Numbered instructions.

**Resolution:** Recommended corrective actions, where known.

**Validation:** How to confirm the issue is resolved.

**Escalation:** Who should be contacted if the developer cannot resolve it.

Include relevant scenarios such as:
- Application unavailable.
- Users unable to log in.
- Database connectivity failures.
- Slow application response.
- HTTP 500 errors.
- API integration failures.
- Background jobs failing.
- Scheduled processes not executing.
- Data not appearing or updating.
- Deployment failures.
- Configuration problems.
- Unexpected application exceptions.

Only include scenarios relevant to the application's actual technology and architecture.

### 3. Critical Application Dependencies

Document every dependency that could cause the application to fail.

For each dependency, include:

| Dependency | Purpose | Environment | How to Check Health | Failure Impact | Support Contact |
|---|---|---|---|---|---|

Include databases, APIs, authentication services, storage, queues, scheduled jobs, and other infrastructure as applicable.

### 4. Emergency Recovery Procedures

Document verified recovery procedures for:
- Restarting the application.
- Restarting background services.
- Recovering failed jobs.
- Restoring database connectivity.
- Rolling back a deployment.
- Disabling a malfunctioning feature, if supported.

Clearly identify actions that require administrator or DBA privileges.

Never recommend destructive database operations, deleting production data, or bypassing security controls as routine troubleshooting steps.

If a recovery procedure cannot be verified, mark it as requiring confirmation rather than inventing instructions.

### 5. Escalation Guide

Create a decision guide explaining when the developer should stop investigating and escalate.

Include:
- Security-related incidents.
- Suspected data loss or corruption.
- Database availability problems.
- Infrastructure failures.
- External service outages.
- Issues requiring elevated privileges.
- Problems with significant business impact.

Include the appropriate contact placeholders.

---

## Phase 5: Database Support Guide

Create a more detailed database reference for developers.

Include:

- Database purpose and responsibilities.
- Important tables and entities.
- Key relationships.
- Primary and foreign key relationships.
- Important indexes, where relevant.
- Stored procedures and views, if used.
- Data retention rules, if identifiable.
- Important queries for diagnosing application problems.
- How to identify recent changes to data.
- How to determine whether a problem originates in the application or database.

Provide safe, read-only diagnostic SQL queries where possible.

Clearly label any query that requires special permissions or could affect production performance.

---

## Phase 6: Junior Developer Learning Guide

Include a section titled "Understanding This Application."

Explain:

1. What the application does in business terms.
2. How a typical user interacts with it.
3. What happens behind the scenes.
4. How the frontend communicates with the backend.
5. How the application accesses data.
6. How authentication and authorization work.
7. How external integrations work.
8. How errors are handled.
9. How to trace a feature from the user interface through the backend to the database.

Include a practical walkthrough of one important application feature.

The walkthrough should show:
- Where the feature starts.
- Which files are involved.
- How the request is processed.
- Where business rules are applied.
- How data is retrieved or saved.
- How the response gets back to the user.

Use actual class names, file paths, and methods from the repository.

Explain unfamiliar terminology in plain language.

---

## Phase 7: Documentation Quality and Validation

Before finalizing the documentation:

1. Verify technical claims against the source code.
2. Verify configuration details against the repository.
3. Do not assume a feature exists simply because a package is installed.
4. Distinguish between implemented functionality and planned functionality.
5. Identify missing information.
6. Identify operational procedures that need confirmation.
7. Check that all placeholders are clearly identified.
8. Check that documentation is understandable to a junior developer.
9. Ensure production support instructions are actionable.
10. Avoid duplicating information unnecessarily.

Use these labels throughout the documentation:

- **Verified:** Confirmed through source code or repository configuration.
- **Needs Confirmation:** Cannot be verified from the repository.
- **Manual Entry Required:** Information that must be supplied by the application owner or operations team.
- **Critical:** Information needed during an incident.

Never fabricate URLs, contact information, server names, database names, credentials, or operational procedures.

---

## Phase 8: Confluence Documentation Structure

Organize the documentation into a logical Confluence page hierarchy.

Use the following proposed structure:

# Application Name - Technical and Support Documentation

## 1. Application Overview
- Application Purpose
- Business Capabilities
- Application Users
- Technology Stack
- System Architecture

## 2. Application Architecture
- Architecture Overview
- Component Responsibilities
- Request and Data Flows
- External Integrations
- Codebase Organization

## 3. Environment and Infrastructure
- Environment URLs
- Environment Differences
- Infrastructure Dependencies
- Configuration Management

## 4. Database Reference
- Database Overview
- Database Connections
- Database Schema
- Important Tables and Relationships
- Diagnostic Queries
- Backup and Recovery

## 5. Developer Guide
- Development Prerequisites
- Local Setup
- Building and Running
- Testing
- Debugging
- Code Organization
- Common Development Tasks

## 6. Deployment and Release Management
- Build Pipelines
- Deployment Process
- Environment Promotion
- Database Migrations
- Validation
- Rollback

## 7. Production Support Runbook
- Initial Incident Response
- Application Health Checks
- Logging and Monitoring
- Common Issues
- Troubleshooting Procedures
- Emergency Recovery
- Escalation Procedures

## 8. Contacts and Ownership
- Application Owner
- Technical Contacts
- Operations Contacts
- Database Contacts
- External Support Contacts

## 9. Junior Developer Learning Guide
- How the Application Works
- Important Workflows
- Feature Walkthrough
- Where to Find Things
- Common Terminology

## 10. Reference Material
- Glossary
- Important Links
- Related Documentation
- Known Issues
- Frequently Asked Questions

You may adjust the structure based on the actual application.

If the documentation is too large for one Confluence page, organize it as a parent page with child pages. Keep the production support runbook easy to locate.

---

## Phase 9: Output and Deliverables

Generate Confluence-ready documentation.

Requirements:

- Use Markdown compatible with Confluence import or conversion.
- Use descriptive headings.
- Use tables for reference information.
- Use numbered lists for procedures.
- Use checklists for operational tasks.
- Use Mermaid diagrams where appropriate.
- Include links between related documentation pages when possible.
- Include placeholders for information that must be supplied manually.
- Make critical operational information easy to find.

Create the documentation under:

`docs/confluence/`

Use the following files as a starting point:

- `README.md` - Documentation index and navigation.
- `01-application-overview.md`
- `02-architecture.md`
- `03-environments-and-infrastructure.md`
- `04-database-reference.md`
- `05-developer-guide.md`
- `06-deployment-and-releases.md`
- `07-production-support-runbook.md`
- `08-contacts-and-ownership.md`
- `09-junior-developer-guide.md`
- `10-reference-material.md`

You may add additional files if necessary.

### Final Review

After generating the files:

1. Review all generated documentation for consistency.
2. Check internal links and relative file references.
3. Check Mermaid diagrams for syntax errors.
4. Confirm that no secrets or sensitive configuration values were included.
5. Confirm that all unknown information has been marked appropriately.
6. Confirm that the production support runbook can be followed independently.
7. Provide a summary of the documentation created.
8. List all outstanding information that requires manual input.

**Important:** Do not modify application source code, configuration, database schemas, or deployment pipelines. This task is documentation-only.

Begin by inspecting the repository and understanding the application. Do not start writing documentation until you have completed an initial assessment of the application architecture and identified any major gaps.