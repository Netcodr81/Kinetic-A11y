---
applyTo: "**/*.py"
---

# Python Instructions

- Follow the repository's existing Python version, dependency management, formatting, typing, and linting conventions. Do not assume a new toolchain.
- Keep Python modules focused and separate domain/application logic from file-system, network, and runtime integration concerns.
- Use type hints for public functions and non-trivial data structures.
- Use clear exceptions and validate inputs at module boundaries.
- Do not silently swallow exceptions. Include useful context while avoiding sensitive data in logs.
- Use structured or consistently formatted logging according to the existing application integration.
- Make processing deterministic where practical and design retryable operations to be idempotent.
- Close files and external resources reliably using context managers.
- Avoid loading entire large documents into memory when streaming or incremental processing is practical.
- Keep dependencies explicit in the appropriate requirements/lock files. Do not assume a package installed in a build-time virtual environment is available in the runtime environment.
- Follow the host application's established Python runtime, module discovery, and deployment conventions (including CSnakes or the established sidecar integration, where applicable).
- Do not introduce a second Python environment or dependency installation mechanism without understanding the existing build and runtime staging process.
- Add tests for classification, extraction, scoring, error handling, and boundary conditions as applicable.
- Do not change scoring rubrics, thresholds, classification rules, or output contracts without explicit requirements and regression analysis.
