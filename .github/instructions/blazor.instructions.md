---
applyTo: "**/*.razor,**/*.razor.cs"
---

# Blazor Instructions

## Rendering and component boundaries
- Prefer static SSR. Use Interactive Server only when actual event handling, client-side state, or persistent interactive behavior requires it.
- Use the narrowest interactive render mode/scope possible; do not make a whole page interactive for one small control.
- Keep components focused on one responsibility.
- Keep business rules and data-access logic out of Razor markup. Delegate to feature handlers/services following established patterns.
- Keep transient UI state local. Share state only when multiple components genuinely need it.
- Keep feature pages and components within their vertical slice where practical.
- Reuse existing components and patterns before introducing new abstractions.

## Forms and state
- Follow the solution's existing `EditForm`, validation, and submission patterns.
- Treat client-side validation as a usability feature, not a security boundary; validate on the server.
- Represent loading, empty, success, validation, and error states explicitly.
- Prevent duplicate submissions where operations are not safe to repeat.
- Propagate cancellation where supported and dispose resources correctly.
- Use `using var` for disposable scopes in component code where appropriate.

## Accessibility and design
- Use semantic HTML and native controls before custom interactive elements.
- Ensure controls have accessible names, labels, descriptions, and associated validation messages.
- Preserve keyboard operation, visible focus, and intentional report-item focusability.
- Manage focus when opening/closing dialogs and after significant state transitions.
- Announce asynchronous status changes appropriately without creating noisy live regions.
- Follow the Sower design system: https://sower-design.nebraska.com/components
- Inspect existing Sower component patterns before writing custom styling or behavior.
- Prefer per-instance class-based styling overrides for component customization.
- Do not use color alone to convey meaning.

## Testing
- Use bUnit for meaningful rendering, form validation, state transition, and authorization-dependent UI tests.
- Test accessible names, labels, validation associations, and keyboard behavior where practical.
- Component tests do not replace server-side authorization tests.
