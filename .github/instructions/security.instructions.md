---
applyTo: "**/*.cs,**/*.razor,**/*.razor.cs,**/*.json,**/*.yml,**/*.yaml"
---

# Security and Authorization Instructions

Treat client input, identifiers, uploaded content, external API responses, and external URLs as untrusted.

## Authorization and resource isolation
- Enforce authorization on the server for every protected read and write operation.
- UI visibility and client-side checks are not authorization.
- Never trust client-provided agency IDs, site IDs, or resource identifiers. Resolve the authenticated user's access before returning or modifying data.
- Prevent IDOR and cross-agency/site data access.
- Apply authorization consistently to queries, commands, handlers, and endpoints.
- Test both permitted and denied access paths, including attempts to access another agency's or site's data.

## Input and external requests
- Validate input on the server using established validation patterns.
- Use parameterized database operations; do not concatenate untrusted input into SQL.
- Validate and constrain server-side outbound URLs and destinations to mitigate SSRF. Consider redirects, DNS resolution, private/link-local addresses, and allowed schemes/hosts where relevant.
- Enforce upload size/type limits and validate file content rather than trusting extensions or client MIME types.
- Treat external service responses as untrusted and validate before mapping or persisting.

## Secrets, logging, and errors
- Never commit secrets or place credentials in source code, test fixtures, or documentation.
- Use approved configuration and secret-management mechanisms.
- Never log passwords, authentication cookies, access tokens, secrets, or sensitive personal data.
- Do not expose stack traces, internal exception details, or sensitive identifiers in user-facing responses.
- Do not weaken authentication, authorization, TLS, or validation to make tests pass.

## Change review
- When modifying authentication, authorization, data access, uploads, URL fetching, or external integrations, identify the relevant threat scenarios and add appropriate tests.
- Report security assumptions and any verification that could not be performed.
