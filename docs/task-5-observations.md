# Project Brain API: Task 5 – Projects CRUD API

**Author:** Reshma Biju  
**Started:** 3 December 2026 · **Completed:** 4 December 2026  
**Status:** Completed (Task 5). Item-based count and progress checks are deferred  
**Technology:** ASP.NET Core Web API (.NET 9), EF Core 9.0.10, SQL Server, Docker, SSMS, Swagger

## Summary

The Projects API now works end to end through a Controller, Service and Repository, with six endpoints: list, get by ID, create, update, pin or unpin, and delete. Reads come from a SQL View, `dbo.vw_ProjectSummary`, that returns item counts, note counts and progress for each project. Writes use the normal `Project` entity and EF Core change tracking. The task also added request and response DTOs, a shared category list with a custom validation attribute, ownership checks, search and category filters, `CancellationToken` support through all layers, and global exception handling with Problem Details. The six endpoints, validation errors, not-found cases, search and category filters and the exception response were tested in Swagger. The View's item counts and progress have not been tested with real Items yet, because the Items API does not exist. The View migration has been applied locally but not to the hosted database.

## Results at a glance

| Check | Result |
|---|---|
| Feature branch `feature/task-5-projects-crud` | Created |
| Two test users inserted locally with fixed GUIDs | Done |
| EF Core SQL logging in `appsettings.Development.json` | Done |
| `ICurrentUser` and `FakeCurrentUser`, registered as Scoped | Done |
| Three request DTOs and three response DTOs | Done |
| Shared `ProjectCategory` list and `AllowedProjectCategory` attribute | Done |
| `vw_ProjectSummary` created by migration `CreateProjectSummaryView` | Done locally. Not applied to the hosted database |
| Repository, Service and Controller | Done. Build succeeded |
| Create, list, get, update, pin and delete in Swagger | Done. 201, 200, 200, 200, 200, 204 |
| Second test user cannot get the first user's project | Done |
| Ownership on PUT, PATCH, DELETE and list | Done |
| SQL View-based project summary reads | Implemented |
| Tracked Project entity for write operations |	Implemented |
| Search, category and combined filters | Done |
| SQL log check of the list query | Done. One SELECT against the View |
| `[ProducesResponseType]` on all endpoints | Done |
| `CancellationToken` through all three layers | Done. Build succeeded. Cancellation not tested |
| Global exception handling | Done. 500 with Problem Details, details in server log |
| N+1 query check |	No N+1 behaviour observed in the Projects list request |
| Counts and progress with real Items | Deferred until the Items API exists |
| Cascade delete with real Items and Notes | Deferred |

## 1. Setup and preparation

- Work was done on a new branch, `feature/task-5-projects-crud`.
- The local `ProjectBrain` database was used. Two test users were inserted directly in SSMS so ownership could be tested before login exists.
- The GUIDs were supplied in the `INSERT` because Task 4 removed `NEWSEQUENTIALID()` from the database. EF Core is not involved in a manual insert, so nothing else would create the `Id`. `CreatedAt` was left out, so the SQL default filled it.
- `PasswordHash` holds a placeholder, so these rows cannot be used as real accounts.

| User | GUID |
|---|---|
| Test User 1 | `11111111-1111-1111-1111-111111111111` |
| Test User 2 | `22222222-2222-2222-2222-222222222222` |

### SQL logging

`appsettings.Development.json` was given a `Logging` section so EF Core shows the SQL it sends.

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

### Observations

- This is not a separate logging system. It is one log category, `Microsoft.EntityFrameworkCore.Database.Command`, switched to Information. The Console provider is on by default, so the output appears in the terminal and is lost when the terminal closes unless it is redirected.
- The environment was confirmed as Development before testing. An environment-specific file overrides matching keys in `appsettings.json`.
- `/health/db` did not produce SQL log lines, because it uses `SqlConnection` and `SqlCommand` directly and not EF Core. SQL logging was first confirmed with the list query.
- A log line such as `Microsoft.EntityFrameworkCore.Database.Command[20101]` has a level, a category and an event ID. The ID is an EF Core logging identifier. It is not an HTTP or SQL Server code.

## 2. Current user abstraction and dependency injection

Authentication is not built yet, so the API needs another way to know who is calling. `ICurrentUser` exposes one property, `UserId`. `FakeCurrentUser` returns the fixed GUID of Test User 1.

```csharp
public interface ICurrentUser
{
    Guid UserId { get; }
}

public class FakeCurrentUser : ICurrentUser
{
    public Guid UserId => Guid.Parse("11111111-1111-1111-1111-111111111111");
}
```

```csharp
builder.Services.AddScoped<ICurrentUser, FakeCurrentUser>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IProjectService, ProjectService>();
```

### Observations

- `UserId => ...` is an expression-bodied read-only property. It is not a method, so it is read as `currentUser.UserId` without brackets.
- The service depends on the interface. When authentication arrives, only the registered implementation changes, and `ProjectService` stays the same. This is dependency inversion. Hardcoding the GUID in every method would need a change in every place.
- **Dependency injection** means a class receives the objects it needs from outside. The constructor stores them in `private readonly` fields. A `static` helper method cannot read those fields, because they belong to one `ProjectService` object.
- **Lifetimes:** Transient gives a new instance each time it is resolved, Scoped gives one per HTTP request, and Singleton gives one for the whole application. The context, repository, service and current user are all Scoped. A Singleton should not depend on a Scoped service.
- The `UserId` always comes from `ICurrentUser`, never from the URL or request body, so a client cannot choose whose data it reads.

## 3. DTOs

The DTOs were designed from the actual screens: the Projects list, the Project detail page and the Edit popup.

| DTO | Fields | Used by |
|---|---|---|
| `CreateProjectRequest` | `Name`, `Description` (optional), `Category` | POST |
| `UpdateProjectRequest` | `Name`, `Description` (optional), `Category` | PUT |
| `UpdateProjectPinRequest` | `IsPinned` | PATCH |
| `ProjectListItemResponse` | `Id`, `Name`, `Description`, `Category`, `IsPinned`, `UpdatedAt`, `TotalItems`, `Progress` | GET list |
| `ProjectDetailResponse` | project fields, `CreatedAt`, `UpdatedAt`, `TotalItems`, four status counts, `Progress`, `TotalNotes` | GET by ID, POST, PUT |
| `UpdateProjectPinResponse` | `Id`, `IsPinned` | PATCH |

### Observations

- Request DTOs carry what the client may send. They have no `Id`, `UserId`, `CreatedAt` or `UpdatedAt`. Response DTOs carry what the screen needs. They include `Id` so React can open, edit, pin and delete the right project.
- Validation attributes sit on request DTOs only, because the backend builds the response DTOs itself.
- `IsPinned` was first put in `UpdateProjectRequest`, then removed. The Edit popup only changes name, description and category, and pinning is a separate star click. Pinning therefore has its own PATCH endpoint.
- The Edit popup labels Description as optional, so `[Required]` was removed from it and the property became `string?`. The database column is `NOT NULL` with a default of an empty string, and a default does not replace an explicit `null`. The service therefore writes `""` when the description is missing.
- A separate `UpdateProjectPinResponse` avoids an extra View query after a pin. The tracked entity already holds the new value.
- The list returns a plain `List<ProjectListItemResponse>`. A wrapper object is only needed once pagination adds a total count and page number.
- Mapping is manual with `Select()`. `Select()` converts each element of a list into another type, like a `foreach`. AutoMapper was not added, because mapping is small and visible this way.

## 4. Category constants and validation

`Constants/ProjectCategory.cs` holds the six category names and an `All` list. It is used in the EF Core check constraint and in API validation, so the list is written once in the application.

```csharp
var allowedCategories = string.Join(
    ", ",
    ProjectCategory.All.Select(c => $"'{c.Replace("'", "''")}'"));

builder.ToTable("Projects", "dbo", table =>
{
    table.HasCheckConstraint("CK_Projects_Category", $"[Category] IN ({allowedCategories})");
});
```

`Validation/AllowedProjectCategoryAttribute.cs` inherits from `ValidationAttribute`, overrides `IsValid()` and fails when the value is not in `ProjectCategory.All`. It returns success for a missing value, so `[Required]` keeps that job. Returning success only means this one rule passed. The attribute is on `Category` in both create and update requests, and `[ApiController]` turns a failure into HTTP 400.

### Observations

- `dotnet ef migrations has-pending-model-changes` reported no changes after the constants refactor. A later migration still produced a drop and add of `CK_Projects_Category` (section 5), so that first check did not predict the change.
- Matching is exact and case-sensitive in C#. `web app` would not match `Web App`.
- Migrations keep the category values as fixed text, and that is intended. A migration records a schema change at one point in time. If it pointed at the current constants, replaying it later could build a different schema. Adding a category later means updating `ProjectCategory.All`, adding a new migration and applying it to each database.
- Keeping the SQL check constraint is not duplication. The API gives a friendly 400, and the database still protects against writes that skip the API.
- `value is not string` checks the type, and `(string)value` casts after the check. A cast on a non-string would throw.

## 5. Read and write models, and the SQL View

Reads and writes use different models. Reads return a keyless read model, `ProjectSummary`, mapped to a View. Writes use the `Project` entity.

| Operation | Model |
|---|---|
| List, get by ID | `ProjectSummary` from `vw_ProjectSummary` |
| Create | New `Project` entity |
| Update, pin, delete | Tracked `Project` entity |

`ReadModels/ProjectSummary.cs` was added, with this mapping in `AppDbContext`:

```csharp
public DbSet<ProjectSummary> ProjectSummaries => Set<ProjectSummary>();

modelBuilder.Entity<ProjectSummary>(entity =>
{
    entity.HasNoKey();
    entity.ToView("vw_ProjectSummary", "dbo");
    entity.Property(p => p.Progress).HasPrecision(5, 2);
});
```

### The View

- The same counts are needed by the Projects page, the Dashboard focus cards and the detail page. A View defines that calculation once, and each query selects what it needs.
- A View is a saved query. It stores no results, so a new Item shows up in the next query without recreating it. It is not faster by itself.
- The View aggregates Items and Notes in two CTEs, then does `LEFT JOIN` from Projects. A direct join of Projects, Items and Notes would multiply rows. A project with 3 Items and 2 Notes would give 6 rows, and the counts would be wrong.
- Status counts use `SUM(CASE WHEN Status = '...' THEN 1 ELSE 0 END)`. `COALESCE(x, 0)` turns the missing summary rows into zero for projects with no Items or Notes. Progress is cast to `DECIMAL(5,2)` and uses `100.0`, so the division is not an integer division.
- The View has no `ORDER BY`, because a View does not guarantee row order. Ordering is applied in the repository.

SQL View calculation
The View uses separate grouped queries for Items and Notes before joining them to Projects.

This avoids multiplying rows when a project has multiple Items and multiple Notes.

COALESCE() is used to return zero for projects without related Items or Notes.

The progress calculation currently implemented is:
\[
Progress =
\begin{cases}
0 & \text{if TotalItems = 0}\\
\frac{CompletedCount}{TotalItems}\times100 & \text{otherwise}
\end{cases}
\]

The current implementation uses completed Items divided by total Items. This is a deliberate Task 5 decision and differs from the original Task 2 design, which specified completed Items divided by committed Items (excluding captured Items). The original rule is recorded in the schema-design document. This difference should be revisited when the progress behaviour is finalised with actual Items data. Pasted text(20261212-152921).txt


Verification status: The SQL View implementation is in place, but actual status counts and progress calculations have not yet been verified with real Item records. This is deferred until Items functionality is implemented.

### The migration

`dotnet ef migrations add CreateProjectSummaryView` showed a warning that no store type was set for the decimal property `Progress`. The `HasPrecision(5, 2)` line above fixes it. The generated migration also held a drop and add of `CK_Projects_Category`, because the new expression is `[Category] IN (...)` and the old one was `Category IN (...)`. EF Core sees that as a changed constraint. The change was kept, and `Down()` restores the old text. EF Core does not create a View from `ToView()`, so the `CREATE VIEW` and `DROP VIEW` were written by hand with `migrationBuilder.Sql()` in `Up()` and `Down()`.

### Observations

- `ToView()` and `HasNoKey()` only tell EF Core how to read the View. Keyless types are never tracked and cannot be saved through EF Core.
- `ProjectSummaries` uses `Set<ProjectSummary>()` as an alternative to `{ get; set; }`. `Set<T>()` is a `DbContext` method and has nothing to do with the C# `set` keyword. Either form works for tables, Views, keyed and keyless types.
- The read and write split is a light version of CQRS. There are no separate handlers and no separate databases.
- A stored procedure was considered. For plain CRUD and these summaries, EF Core and one View are enough, so no procedure was added.

## 6. Repository layer

| Method | Returns | Notes |
|---|---|---|
| `GetAllByUserIdAsync(userId, search, category, ct)` | `List<ProjectSummary>` | View query, `CreatedAt DESC` |
| `GetByIdAsync(projectId, userId, ct)` | `ProjectSummary?` | View query |
| `GetTrackedByIdAsync(projectId, userId, ct)` | `Project?` | Tracked entity for update, pin and delete |
| `Add(project)` | none | Marks the entity as Added |
| `Delete(project)` | none | Marks the entity as Deleted |
| `SaveChangesAsync(ct)` | `int` | Sends the pending SQL |

### Observations

- There is no `Update()` method. An entity loaded by `GetTrackedByIdAsync()` is already tracked, so changing a property and saving is enough.
- `Add()` and `Delete()` are synchronous because they only change tracking state. Database I/O happens in `ToListAsync()`, `FirstOrDefaultAsync()` and `SaveChangesAsync()`, which are the async ones. Async does not make SQL Server faster. It frees the thread while waiting.
- Every single-project query filters on both `Id` and `UserId`. A project that exists but belongs to someone else looks the same as a missing one.
- The tracked method started as `GetEntityByIdAsync`, then `GetByIdForUpdateAsync`, and ended as `GetTrackedByIdAsync`, because it serves update, pin and delete.
- **Change tracking:** a new entity is Added, a loaded one is Unchanged, a changed one is Modified, a removed one is Deleted, and one outside the context is Detached. `SaveChangesAsync()` writes Added, Modified and Deleted entries and returns how many entries it wrote. The count is not the number of SQL statements.
- After an insert, `SaveChangesAsync()` copies database-generated values such as `CreatedAt` back to the same object, so no second query is needed. EF Core assigns the `Id` when `Add()` is called.
- Each request gets a new context, and each context tracks its own objects. A project created in one request is loaded again as a new object in the next one.

## 7. Service layer

| Operation | What it does |
|---|---|
| `GetAllAsync` | Gets the user ID, reads summaries, maps to `ProjectListItemResponse` |
| `GetByIdAsync` | Reads one summary, returns `null` when it is missing or not owned |
| `CreateAsync` | Builds a `Project` with the current `UserId`, trims input, saves, returns a detail response with zero counts |
| `UpdateAsync` | Loads the tracked project, changes name, description and category, sets `UpdatedAt = DateTime.UtcNow`, saves, re-reads the summary |
| `UpdatePinAsync` | Loads the tracked project, sets `IsPinned`, saves. `UpdatedAt` is left alone |
| `DeleteAsync` | Loads the tracked project, marks it deleted, saves, returns `true` or `false` |

### Observations

- The service has no `userId` parameter. It reads `_currentUser.UserId` itself, so the caller cannot pass someone else's ID.
- An empty list from `ToListAsync()` is a normal result and maps to an empty list. A single-result query returns `null` when nothing matches, so `GetByIdAsync` checks for `null` before mapping.
- Input is trimmed in create and update with `Trim()`. `Description?.Trim() ?? ""` handles a missing description.
- One private static helper, `MapToDetailResponse()`, replaced two copies of the same mapping. It is `static` because it only uses its parameter and no instance fields.
- In update, a missing summary after a successful save throws `InvalidOperationException`. The `!` null-forgiving operator was not used, because it only hides the compiler warning and does not check the value. The check was needed because the project could be gone between the save and the View query.
- Pinning and unpinning do not change `UpdatedAt`, because they do not edit the project's details.
- Update and create do not check categories. Validation happens before the request reaches the service.

## 8. Controller layer

| Method | Route | Success | Other |
|---|---|---|---|
| GET | `/api/Projects` | 200 | |
| GET | `/api/Projects/{projectId}` | 200 | 404 |
| POST | `/api/Projects` | 201 | 400 |
| PUT | `/api/Projects/{projectId}` | 200 | 400, 404 |
| PATCH | `/api/Projects/{projectId}/pin` | 200 | 400, 404 |
| DELETE | `/api/Projects/{projectId}` | 204 | 404 |

### Observations

- `[ApiController]` runs model validation and returns 400 without checking `ModelState` by hand. `[Route("api/[controller]")]` turns `ProjectsController` into `/api/projects`. `{projectId:guid}` rejects a bad ID in the route.
- `CreatedAtAction(nameof(GetById), new { projectId = project.Id }, project)` returns 201 with a `Location` header. It only builds the URL. It does not call `GetById`. The anonymous object supplies the route parameter that `GetById` expects.
- `[ProducesResponseType]` only documents what an action can return in Swagger. It does not produce or enforce the response.
- The controller has no database code and no business rules.

## 9. Search and category filters

The existing list endpoint takes two optional query parameters, `search` and `category`, read with `[FromQuery]`. No new endpoint, View change or migration was needed.

```text
GET /api/Projects?search=spot
GET /api/Projects?category=AI%20%2F%20Chatbot
GET /api/Projects?search=spot&category=AI%20%2F%20Chatbot
```

```csharp
var query = _context.ProjectSummaries.Where(p => p.UserId == userId);

if (!string.IsNullOrWhiteSpace(search))
    query = query.Where(p => p.Name.Contains(search) ||
                             (p.Description != null && p.Description.Contains(search)));

if (!string.IsNullOrWhiteSpace(category))
    query = query.Where(p => p.Category == category);

return await query.OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);
```

### Observations

- The ownership filter comes first, so a search can never reach another user's rows.
- Nothing runs until `ToListAsync()`, so the filters become part of one SQL query. `Contains()` becomes a SQL `LIKE`. Case sensitivity follows the database collation, which was not checked.
- No match returns an empty list with 200.
- **Pagination was left out on purpose.** Page size would be fixed in the backend, and the offset would be `(page - 1) * pageSize`, with `Skip()` and `Take()` or `OFFSET` and `FETCH NEXT`. A personal tracker does not need it yet, and the same endpoint can take it later. Streaming is a different idea and is not needed.

## 10. CancellationToken

A `CancellationToken` parameter was added to the six controller actions, the service methods and the async repository methods. The token is passed to `ToListAsync`, `FirstOrDefaultAsync` and `SaveChangesAsync`. `Add()` and `Delete()` do not take one.

### Observations

- `CancellationToken` is a .NET type. ASP.NET Core already keeps a request token in `HttpContext.RequestAborted`, and it fills an action parameter of this type. React does not send it. It is unrelated to a JWT.
- Before this change the token existed but never reached EF Core, so a cancelled request could leave a query running.
- Cancellation is cooperative. It does not roll back a write that already finished. A POST can insert a row and then lose the connection before the response arrives.
- On the frontend, a fetch is cancelled only if React calls `AbortController.abort()`, for example in a `useEffect` cleanup, a new search handler or a Cancel button. The browser then drops the request and ASP.NET Core flips the token. Navigating away does not do this by itself.
- Only the build was checked. Cancellation itself is not tested. A later test can pass a token that is already cancelled, and a full test needs React.

## 11. Global exception handling

```csharp
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
```

- `AddProblemDetails()` registers the service that builds a standard error body. `UseExceptionHandler()` is middleware that catches exceptions nothing else caught. It sits early in the pipeline so it can see errors from everything after it.
- Expected outcomes are not exceptions. `NotFound()` and the automatic 400 are normal responses. Only unexpected failures, including the `InvalidOperationException` thrown in `UpdateAsync`, reach the handler.
- A temporary endpoint, `/test-exception`, threw an `InvalidOperationException`. The client got HTTP 500 with a Problem Details body: `type`, `title` "An error occurred while processing your request.", `status` 500 and a `traceId`. The message text was not in the response. The terminal showed the exception type, message and stack trace.
- Middleware is a component that handles a request and response in order. `UseAuthentication()` identifies the caller, `UseAuthorization()` checks what they may do, and `UseHttpsRedirection()` sends HTTP to HTTPS. A controller is not middleware.
- The `Middleware` folder was not used. The built-in handler was enough.

## 12. SQL query check and N+1

The list endpoint was called and the EF Core SQL log was read. It showed one SELECT against `vw_ProjectSummary` with the `UserId` condition, the search `LIKE` conditions and the category condition when they were supplied. It was ordered by `CreatedAt DESC`. The mapping to DTOs happens in memory and runs no queries.

The **N+1 problem** is one query for a list plus one more query for each row's related data, so 10 projects give 11 queries. It is avoided here because the View returns the counts in the same query. Execution times were seen in the log, but they are single development readings and are not recorded as a benchmark.

## 13. Problems met and what they taught

- **Dependency injection error before the first request.** A service or repository was not registered. Fix: register `ICurrentUser`, `IProjectRepository` and `IProjectService` in `Program.cs`. Lesson: every constructor dependency needs a registration.
- **Warning about `decimal` `Progress` with no store type.** EF Core did not know the precision of the View column. Fix: `HasPrecision(5, 2)` in the `ProjectSummary` mapping. Lesson: a read model needs the same type details as a table.
- **Migration included a change to `CK_Projects_Category`.** The constants refactor changed the SQL text from `Category IN` to `[Category] IN`. Fix: keep it, and keep the old text in `Down()`. Lesson: a text change counts as a change, even with the same meaning. The earlier `has-pending-model-changes` check did not warn about it.
- **Migration did not create the View.** `ToView()` only maps an existing View. Fix: write `CREATE VIEW` in `Up()` with `migrationBuilder.Sql()` and `DROP VIEW` in `Down()`. Lesson: EF Core does not build Views from the mapping.
- **A keyless View model cannot be updated.** The first repository returned summaries for everything. Fix: a second method, `GetTrackedByIdAsync`, returns the real entity for writes. Lesson: read model and write model are separate.
- **`updatedProject!` hid a possible null.** Fix: an explicit check, then an exception if the project is gone. Lesson: `!` silences the compiler and checks nothing.
- **Setup steps differed from the real code.** The first logging idea assumed `/health/db` used EF Core, and it did not. Lesson: check which data access path an endpoint uses before expecting its SQL in the log.

Category validation
Created a shared ProjectCategory constants class containing the allowed project categories.

Created a custom AllowedProjectCategoryAttribute validation attribute to validate the supplied category.

The attribute is applied to the Category property in both creation and update request DTOs.

The [ApiController] attribute automatically handles model validation failures and returns HTTP 400 Bad Request.
Validation rules
- Project name is required and limited to 60 characters.
- Description is optional and limited to 200 characters.
- Category is required and limited to 30 characters.
- Category must match one of the allowed values.
- Whitespace-only project names are rejected by required-field validation.

## 14. Concepts learned

1. **Controller, Service, Repository.** HTTP handling, business rules and data access kept apart.
2. **Dependency injection, dependency inversion and lifetimes.** Transient, Scoped and Singleton.
3. **Properties, constructors and `static`.** Expression-bodied properties, instance fields set in the constructor, and static helpers that use no instance data.
4. **`using` and namespaces.** `using` lets a file refer to a type by its short name.
5. **Request DTO versus response DTO.** What may come in versus what goes out.
6. **Manual mapping with `Select()`.** Each element becomes a new object.
7. **Custom `ValidationAttribute`.** Inheritance, `IsValid()` and `ValidationResult`. `[ApiController]` turns failures into 400.
8. **Pattern matching and casting.** `is not string` and `(string)value`.
9. **Null handling.** `null` from single-result queries, empty lists from list queries, and the `!` operator.
10. **Entity, read model and DTO.** A table class, a View or query result class, and an API shape.
11. **`DbSet`, `Set<T>()` and keyless types.** Access points, an alternative way to get one, and types with no key.
12. **Change tracking and entity states.** Added, Unchanged, Modified, Deleted, Detached, and saving back generated values.
13. **I/O and async.** Only calls that reach the database need the async form.
14. **SQL View, CTE, `CASE`, `COALESCE` and `CAST`.** Reusable aggregation without row multiplication.
15. **View versus stored procedure.** A View is selected from and filtered. A procedure is executed.
16. **Light CQRS.** Reads and writes follow separate paths.
17. **Migrations are history.** Fixed SQL values, not references to current constants.
18. **LINQ query building.** Conditions are added step by step, and the query runs at the end.
19. **Offset pagination.** `OFFSET`, `FETCH NEXT` and `(page - 1) * pageSize`.
20. **`CancellationToken` and `AbortController`.** Cooperative cancellation from React to EF Core.
21. **HTTP results and `CreatedAtAction`.** 200, 201, 204, 400, 404 and 500, with a URL built for the new resource.
22. **Middleware and the pipeline.** Order matters. Authentication comes before authorization, and the exception handler comes first.
23. **Problem Details and server logs.** A safe body for the client, full detail in the log.
24. **N+1 queries and SQL logging.** Counting the SQL commands for one request.

## 15. Decisions

- Controller, Service and Repository, with business rules only in the service.
- `ICurrentUser` with a temporary `FakeCurrentUser`. The user ID is never taken from the client.
- DTOs for all input and output. Pin is a separate PATCH with its own request and response.
- `Description` is optional in the API and stored as an empty string.
- Shared `ProjectCategory` list, used by the check constraint and the validation attribute.
- Reads from `vw_ProjectSummary`. Writes through the tracked `Project` entity.
- Progress is calculated in the View as done items divided by all items, and zero when there are no items.
- Search and category filters on the existing list endpoint. Ordering stays `CreatedAt DESC`.
- 404 for a missing project and for a project owned by someone else.
- Pinning does not change `UpdatedAt`. Updating details sets it to `DateTime.UtcNow`.
- `CancellationToken` through every async layer.
- Built-in exception middleware with Problem Details, and no custom middleware.
- Pagination, AutoMapper and stored procedures were left out for now.

## 16. What this proves, and what it does not

- The six endpoints work through all three layers, with the results seen in Swagger.
- Ownership is checked in the query, and a second user could not read the first user's project.
- Validation rejects an empty name and an unknown category before the service runs.
- The filters run in SQL Server, and the list endpoint ran one query against the View.
- A deliberate exception returns a safe 500, and the details go only to the server log.
- The View's status counts and progress are not proven. No Items exist, so only zero values were seen, and the rule is not final (see open items).
- Cascade delete from a project to its Items and Notes has not been tested with real rows.
- Cancellation is wired through but not tested. The hosted database has no View yet, so none of this has run against the hosted site.
- Nothing here tests the React frontend. It is not connected to the API.

## 17. Architecture

```text
React frontend (Vercel)  -- not connected yet
        |
        v
ProjectsController
        |
        v
ProjectService  -- reads ICurrentUser for the user ID
        |
        v
ProjectRepository
        |
        v
AppDbContext (EF Core)
        |
        +--> Project entity (writes)  --> dbo.Projects
        +--> ProjectSummary (reads)   --> dbo.vw_ProjectSummary
                                          (built from Projects, Items, Notes)
```

## Open items

1. **Apply the View migration to the hosted database.** `CreateProjectSummaryView` has only been applied locally. It also changes `CK_Projects_Category` text. Check the hosted schema first (carried from Task 4), then update the hosted database before deploying the Projects API.
2. **Test counts and progress with real Items.** Insert or create Items in each status and check the four counts, `TotalItems` and `Progress`.
3. **Test cascade delete.** Delete a project that has Items and Notes and check both tables.
4. **Test cancellation.** Use a token that is already cancelled in a test, and later an `AbortController` from React.
5. **Add constants for Item `Type` and `Status`.** Only Category has a shared list so far (carried from Task 4).
6. **Keep Items and Notes edits in step with the project.** The design says an Item or Note change also updates the project's `UpdatedAt`, in one transaction.
7. **Check search case sensitivity.** `Contains()` follows the database collation, and the local and hosted collations are still to be compared (carried from Task 2).
8. **Replace `FakeCurrentUser`.** Authentication should read the user ID from the token claims.
9. **Connect React.** The Projects page, including search and category, and `AbortController`.
10. **Pagination.** Add it when the list needs it.
11. **Commit and merge.** Review the changed files, confirm no secrets or publish profiles are included, commit `feature/task-5-projects-crud` and merge to `develop`.
12. **Carried forward from Task 3 and Task 4.** The public `/health/db` endpoint, a limited SQL login for the API, the .NET 10 retarget and turning Remote access off again.

## Conclusion

Task 5 built the Projects API as a Controller, Service and Repository on top of the Task 4 data layer. Reads use a SQL View, and writes use tracked entities. Ownership, validation, filters, cancellation support and safe error handling are in place, and the main paths were tested in Swagger. What remains is to test the View's counts and progress with real Items, decide the final progress rule, check cascade delete, apply the View migration to the hosted database and connect React.

**Status: completed. Next: Task 6:Items and Notes, end to end**
