---
applyTo: "**/*Tests/**/*.cs,**/*.Tests.csproj,**/*Test.cs"
---

# Testing Instructions

Established stack: xUnit, Shouldly, bUnit, Testcontainers, and NSubstitute. Use the frameworks already adopted by the relevant project; do not add a framework without a clear need.

## Test design
- Test externally observable behavior, business rules, invariants, and important failure modes—not private implementation details.
- Organize tests by feature and behavior, following the production structure where practical.
- Use descriptive names that state the scenario and expected outcome.
- Follow nearby naming, capitalization, and assertion conventions.
- Do not add Arrange/Act/Assert comments.
- Keep tests deterministic and independent. Avoid sleeps, timing assumptions, and shared mutable state.
- Use test data that makes the scenario clear. Avoid excessive setup and brittle snapshots.

## Test categories
- Unit tests: domain logic, aggregates, value objects, validators, and isolated application behavior. Avoid infrastructure dependencies.
- Integration tests: EF Core persistence, handlers, endpoints, external boundaries, and authorization. Use realistic infrastructure; prefer Testcontainers where appropriate.
- Component tests: bUnit for rendering, validation, state transitions, loading/error/empty states, and authorization-dependent UI.
- Component tests do not replace server-side authorization tests.

## Mocking and persistence
- Do not mock EF Core query behavior or `IQueryable` execution.
- Use NSubstitute only at meaningful boundaries.
- Prefer real implementations for simple value objects and deterministic domain logic.
- Do not mock the system under test.

## Coverage and project organization
- Add or update tests for changed behavior, including relevant negative and boundary cases.
- Include agency/site isolation and authorization cases when protected resources are involved.
- Create a separate test project when it provides a meaningful project/test boundary. Do not automatically create one for every Contracts or abstractions project.
- Do not enforce one test class per production class when grouping by behavior is clearer.
- Run the narrowest relevant tests first, then broader tests when practical. Report exactly what ran.
