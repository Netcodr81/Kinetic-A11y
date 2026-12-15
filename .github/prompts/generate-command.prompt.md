---
description: >-
  Reusable prompt for generating a new command feature that follows
  the existing command, validator, handler, and test patterns.
---

# Command Generation Prompt

You are generating a new **command** for the current solution.

Follow the repository's established patterns exactly. Match naming, folder structure, contracts, handler shape, validation style, result types, logging, and tests already present in the codebase.

## First: discover and follow local conventions

Before writing code, inspect the existing command features in the target module and follow those patterns.

Focus on:
- **Feature location**: `Features\FeatureName\...`
- **Contracts project**: command contract, request model, validator
- **Implementation project**: command handler
- **Tests project**: handler tests in matching feature path
- **Result shape**: `Result`, `Result<T>`, `NotFound`, `Invalid`, `Error`, `Success`
- **Mediator interfaces**: `ICommand<Result>` or `ICommand<Result<T>>`
- **Validation**: FluentValidation rules close to the request or command
- **Persistence**: EF Core via `IDbContextFactory<TContext>`
- **Logging**: structured logging with existing message style
- **Domain rules**: use aggregates/value objects/entities already in the module
- **Web usage**: if relevant, match how pages/forms construct requests and send commands

If a strong module-specific pattern exists, prefer it over general guidance.

## Architecture rules

Follow these repo rules:
- Modular monolith with vertical-slice feature organization
- Keep all files inside the feature slice; do not create cross-cutting `Services`, `Repositories`, `DTOs`, or `Controllers`
- Commands mutate state; handlers orchestrate, not heavy business logic
- Use EF Core directly; no generic repository
- Use FluentValidation for externally supplied data
- Preserve type safety; avoid `as any`-style shortcuts or unnecessary casts
- Reuse existing helpers, entities, value objects, and mapping patterns before adding new code
- Keep behavior explicit; do not add silent fallbacks or broad error swallowing
- Prefer `sealed` classes and records when that matches local conventions
- Use async/await throughout

## Generate the full command slice

Create all files needed for a complete command feature, not just the command type.

Depending on the feature, that usually includes:
1. **Command contract** in the module's `*.Contracts` project
2. **Request model** if the command accepts a non-trivial payload
3. **Validator** for the request and/or command, following existing patterns
4. **Handler** in the module implementation project
5. **Any directly related DTOs or response contracts** only if the pattern requires them
6. **Unit tests** for the handler in the matching test project and folder

## Contract patterns to follow

Use the simplest contract that matches the existing feature style:
- Simple scalar command:
  `public sealed record DeleteThingCommand(int ThingId) : ICommand<Result>;`
- Request-based command:
  `public sealed record AddThingCommand(AddThingRequest Request) : ICommand<Result<int>>;`

If existing features put validation on the request, do that.
If existing features put validation on the command for scalar parameters, do that.

## Handler expectations

Handlers should:
- Accept only required dependencies through constructor injection
- Use `IDbContextFactory<TContext>` when that is the module pattern
- Load only data actually needed
- Validate entity existence and return `Result.NotFound(...)` when appropriate
- Return `Result.Invalid(...)` for domain/validation failures consistent with existing code
- Persist changes with `SaveChangesAsync`
- Log errors with structured logging
- Return clear `Result.Success()` / `Result.Success(value)` on success
- Keep business invariants in domain entities where that pattern already exists

Do not introduce unrelated abstractions.

## Error handling

Match existing repo behavior:
- Do not silently ignore invalid input
- Do not add broad fallback behavior that hides failures
- Surface errors with the same `Result` patterns already used in the module
- If the surrounding codebase uses `try/catch` in handlers, follow that style and log the exception
- Keep error messages consistent with nearby features

## Tests

Create matching unit tests for the command handler.

Follow existing test conventions:
- xUnit
- Shouldly
- NSubstitute where needed
- Same feature-oriented folder structure
- One test class per handler

Cover:
- happy path
- invalid input or validation-driven behavior
- missing entity / not found case when applicable
- domain rule failures
- exception path if the handler pattern includes logged error handling
- meaningful state changes and persisted effects

Use realistic fixtures. Assert actual behavior, not only non-null results.

## Output requirements

Produce complete, buildable code that fits the target module's conventions.

When generating the feature:
1. Inspect similar commands in the same module first
2. Reuse existing request/response/DTO/entity/value object patterns
3. Generate all required files in the correct feature folders
4. Update only directly related code paths if wiring is required
5. Add or update tests that prove the command works

## Input you will receive

You will be given:
- target module
- feature name
- command name
- business behavior
- request fields
- expected result type
- any special validation or domain rules

## Deliverable format

Return:
1. file-by-file code for each new or changed file
2. brief notes only when a naming or pattern choice required judgment

Prefer the repository's current style over generic CQRS examples.