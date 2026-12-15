---
applyTo: "**/*DbContext*.cs,**/*EntityConfiguration*.cs,**/*Configurations/*.cs,**/Migrations/**/*.cs"
---
# EF Core and Persistence Instructions

- Follow the repository's existing DbContext, schema, naming, and configuration conventions.
- Use Fluent API configuration. Keep persistence configuration in the appropriate Infrastructure project.
- Do not use lazy loading or introduce generic repositories.
- Keep EF Core types and persistence concerns out of domain models and Contracts projects.
- Inspect existing entity configurations and migrations before changing relationships, keys, conversions, indexes, or column definitions.
- Use `AsNoTracking()` for read-only queries where appropriate.
- Project directly to response models when full entity materialization is unnecessary.
- Load only required columns and relationships.
- Avoid N+1 queries; inspect generated query behavior for non-trivial data access changes.
- Use database constraints for important uniqueness and integrity requirements where appropriate.
- Use transactions when a group of database operations must succeed or fail together.
- Avoid unnecessary `SaveChangesAsync` calls within one unit of work.
- Pass `CancellationToken` to asynchronous EF Core operations.
- Do not mock EF Core query behavior in integration tests; use a realistic relational provider or Testcontainers as established by the solution.
- Treat migrations as deployment artifacts. Never apply migrations automatically during application startup.
- Consider existing data, deployment ordering, backward compatibility, and rollback implications when creating migrations.
- Call out destructive or data-transforming migrations explicitly.

## Relationship and Foreign Key Configuration

- Prefer EF Core shadow foreign keys over explicit foreign key properties on domain entities.
- Do not add FK properties to domain entities solely to support EF Core relationships.
- Configure relationships and shadow foreign keys explicitly using the Fluent API.
- Use `HasOne()`, `WithMany()`, `HasForeignKey()` and `HasPrincipalKey()` as appropriate.
- Give shadow FK properties clear, consistent names that follow the established naming convention (for example, `AgencyId`, `SiteId`, or `DocumentId`).
- When configuring a shadow FK, explicitly specify its type when necessary using `Property<T>()` or the appropriate relationship configuration.
- Keep navigation properties when they represent meaningful domain relationships.
- Do not introduce shadow properties for domain attributes that are actual business concepts or need to be directly accessed by application logic.
- Use shadow FKs in queries through EF Core's `EF.Property<T>()` when direct FK access is required.
- Ensure shadow FK relationships have appropriate indexes, delete behaviors, and database constraints.
- Do not expose EF Core shadow properties through domain contracts or API response models unless explicitly required.
