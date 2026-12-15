---
applyTo: "**/*.ts,**/*.tsx,**/*.js,**/*.mjs,**/*.cjs"
---

# TypeScript and JavaScript Instructions

- Follow the repository's existing Node.js version, package manager, module system, formatting, linting, and build conventions.
- Do not introduce a new package manager or runtime version without an explicit reason.
- Prefer TypeScript and explicit types for maintained application code where the project supports them.
- Keep modules focused and expose stable, documented interfaces at process boundaries.
- Validate data received over standard input, files, HTTP, or other process boundaries.
- For .NET-to-Node sidecar communication, follow the established protocol exactly. Keep stdout reserved for protocol messages; send diagnostics to stderr.
- Handle malformed input, process termination, timeouts, cancellation, and unexpected child-process exits deliberately.
- Avoid starting a new Node process for every request when the established design uses a persistent sidecar.
- Do not introduce an HTTP server when the established integration uses standard input/output.
- Make operations safe to retry where appropriate and avoid duplicate side effects.
- Keep dependencies explicit and avoid unnecessary packages.
- Add tests for protocol behavior, serialization, error paths, and compatibility with the .NET caller.
- Do not change scoring formulas, classification behavior, or data contracts without explicit requirements and regression analysis.
