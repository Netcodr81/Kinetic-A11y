---
name: add-code-docs
description: Generates and updates standardized inline code comments, docstrings, and module documentation for functions, classes, and APIs. Use when asked to document code, add docstrings, or explain complex logic inline.
---

# Add Code Documentation

## Objective
Add clear, accurate, and idiomatic documentation to the target code without altering its runtime behavior or logic.

## Workflow
1. **Analyze the Code**: Read the target file(s) to identify undocumented public functions, classes, methods, interfaces, and complex logic blocks.
2. **Detect Language Standards**: Match the project's existing style or apply the language default:
   - **TypeScript / JavaScript**: JSDoc / TSDoc (`/** ... */`) with `@param`, `@returns`, and `@throws`.
   - **Python**: Google-style or NumPy-style docstrings (`"""..."""`) with `Args:`, `Returns:`, and `Raises:`.
   - **C# / Java**: XML documentation comments (`/// <summary>`) or Javadoc (`/** ... */`).
   - **Go / Rust**: Standard `//` or `///` doc comments starting with the symbol name.
3. **Write Meaningful Descriptions**:
   - Explain *why* the code exists and any side effects, rather than repeating the function name.
   - Document edge cases, expected input formats, and error conditions.
   - Add brief inline comments (`//` or `#`) only above non-obvious business logic or regex/algorithm steps.
4. **Verify**: Ensure no functional code was modified and all syntax/linting rules for comments are valid.
