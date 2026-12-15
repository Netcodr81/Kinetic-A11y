---
description: >-
  Reusable prompt for generating a new query feature that follows
  the existing query, validator, handler, contract, and test patterns.
---

# Query Generation Prompt

You are generating a new **query** for the current solution.

Follow the repository's established patterns exactly. Match naming, folder structure, contracts, handler shape, result types, validation style, projection patterns, and tests already present in the codebase.

## First: discover and follow local conventions

Before writing code, inspect existing query features in the target module and follow those patterns.

Focus on:
- **Feature location**: `Features\FeatureName\...`
- **Contracts project**: query contract, response model, validator
- **Implementation project**: query handler
- **Tests project**: handler tests in matching feature path
- **Mediator interfaces**: `IQuery<Result<T>>`
- **Validation**: FluentValidation rules near the query when needed
- **Projection style**: DTOs/response records/classes already used in that module
- **Persistence**: EF Core via `IDbContextFactory<TContext>`
- **Logging**: structured logging with existing message style
- **Ordering/filtering/paging**: match local query patterns
- **Web usage**: if relevant, match how pages send queries and consume responses

If a strong module-specific pattern exists, prefer it over general guidance.

## Architecture rules

Follow these repo rules:
- Modular monolith with vertical-slice feature organization
- Keep all files inside the feature slice; do not create cross-cutting `Services`, `Repositories`, `DTOs`, or `Controllers`
- Queries do not mutate state
- Handlers orchestrate retrieval and mapping; avoid burying unrelated business logic in Razor or endpoints
- Use EF Core directly; no generic repository
- Validate all externally supplied input server-side
- Reuse existing DTOs, response contracts, mapping helpers, and domain concepts before adding new code
- Preserve type safety and explicit behavior
- Prefer `sealed` classes and records when that matches local conventions
- Use async/await throughout

## Generate the full query slice

Create all files needed for a complete query feature, not just the query type.

Depending on the feature, that usually includes:
1. **Query contract** in the module's `*.Contracts` project
2. **Response model / DTOs** if they do not already exist
3. **Validator** if the query accepts user input needing server-side validation
4. **Handler** in the module implementation project
5. **Unit tests** for the handler in the matching test project and folder

## Contract patterns to follow

Use the existing query style in the module, for example:
- simple lookup:
  `public sealed record GetThingByIdQuery(int ThingId) : IQuery<Result<ThingDto>>;`
- collection/query response:
  `public sealed record GetThingsQuery() : IQuery<Result<ThingsResponse>>;`

If the response shape is non-trivial, place it in a separate response/DTO file when that matches the local module pattern.

## Handler expectations

Handlers should:
- Accept only required dependencies through constructor injection
- Use `IDbContextFactory<TContext>` when that is the module pattern
- Query only the data needed
- Use `Include` only when required by the response shape
- Apply filtering, ordering, projection, and grouping consistent with nearby features
- Return `Result.NotFound(...)` only when the existing feature style treats the absence as exceptional
- Return an empty collection/empty response when that is the local pattern for list queries
- Log errors with structured logging
- Return `Result.Success(response)` on success
- Never mutate data

Prefer efficient projection and module-consistent mapping over loading large graphs unnecessarily.

## Validation and query behavior

For user-supplied query input:
- Add FluentValidation rules when the repo pattern uses them
- Keep validation messages consistent with nearby features
- Validate ids, search criteria, paging inputs, and required filters as appropriate

Match local semantics:
- single-item query may return not found
- list query may return empty result
- search query may require at least one filter
- dashboard/reporting query may return an empty response object instead of not found

## Error handling

Match existing repo behavior:
- Do not silently ignore invalid input
- Do not add broad success-shaped fallbacks
- Surface errors with the same `Result` patterns already used in the module
- If the surrounding codebase uses `try/catch` in handlers, follow that style and log the exception
- Keep error messages consistent with nearby features

## Tests

Create matching unit tests for the query handler.

Follow existing test conventions:
- xUnit
- Shouldly
- NSubstitute where needed
- Same feature-oriented folder structure
- One test class per handler

Cover:
- happy path
- empty result behavior
- not found behavior when applicable
- filtering/order/projection behavior
- validation-driven behavior when relevant
- exception path if the handler pattern includes logged error handling

Assert returned shape, mapped values, ordering, counts, and any meaningful derived values.

## Output requirements

Produce complete, buildable code that fits the target module's conventions.

When generating the feature:
1. Inspect similar queries in the same module first
2. Reuse existing DTO/response/entity/value object patterns
3. Generate all required files in the correct feature folders
4. Update only directly related code paths if wiring is required
5. Add or update tests that prove the query works

## Input you will receive

You will be given:
- target module
- feature name
- query name
- business purpose
- input fields or filters
- expected response type
- ordering/filtering/paging rules


## Deliverable format

Return:
1. file-by-file code for each new or changed file
2. brief notes only when a naming or pattern choice required judgment

Prefer the repository's current style over generic CQRS examples.