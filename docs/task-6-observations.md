# Project Brain API: Task 6 – Items and Notes API

**Author:** Reshma Biju  
**Started:** 8 December 2026 · **Completed:** 9 December 2026  
**Status:** Completed (Task 6)  
**Technology:** ASP.NET Core Web API (.NET 9), EF Core 9.0.10, SQL Server, Docker, SSMS, Swagger

## Summary

The Items and Notes APIs were built end to end with the Controller, Service and Repository layers from Task 5. Items support create, read, update, search, filter, status change and delete under a Project. Notes support create, read, update, search and delete. Both use nested routes under `/api/projects/{projectId}`, and every operation checks ownership through the parent Project. The task also added shared `ItemType` and `ItemStatus` constants, custom validation attributes with a configurable `AllowEmpty` option, API-level defaults, a global UTC `DateTime` converter, matching parent and child timestamps, and idempotent status changes. Everything was tested through Swagger on the local database, including a second-user ownership test, Project progress, cascade deletion and SQL logging. Real authentication, automated xUnit tests, React integration and hosted deployment of the new migrations are still to do.

## Results at a glance

| Check | Result |
|---|---|
| Feature branch `feature/task-6-items-notes` | Created |
| Shared `ItemType` and `ItemStatus` constants with `All` lists | Done |
| Item Type and Status check constraints built from the constants | Done |
| Item DTOs (create, update, change status, response) | Done |
| Note DTOs (create, update, response) | Done |
| Custom Item Type and Status validation attributes | Done |
| Configurable `AllowEmpty` validation behaviour | Done |
| API defaults for Item Type and Status | Done, tested |
| Database defaults for Item Type and Status | Done (migration `AddDefaultItemType`) |
| API and database default for Project Category | Done (migration `AddProjectCategoryDefault`), tested |
| `ItemRepository` and `NoteRepository` | Done |
| `ItemService` and `NoteService` | Done |
| `ItemsController` and `NotesController` | Done |
| Scoped dependency injection registrations | Done |
| Item and Note ownership checks | Done, tested |
| Second-user ownership test using `FakeCurrentUser` | Passed |
| Search and filter query parameter validation | Failed at first, fixed, then passed |
| `CancellationToken` through all layers | Implemented and checked in code. Forced cancellation not tested |
| Parent Project `UpdatedAt` on every Item and Note write | Tested |
| UTC `DateTime` value converter (JSON ends in `Z`) | Done, verified |
| Identical child and parent timestamps on creation | Done, tested at database precision |
| Idempotent Item status change | Done, tested |
| Project counts and progress after Item changes | Passed |
| Cascade deletion of Items and Notes | Passed |
| SQL logging and N+1 check | Checked, no N+1 seen |
| Manual Swagger testing | Passed |
| New migrations on the hosted MonsterASP.NET database | Not done yet |
| Automated xUnit tests | Not written yet |
| Documentation commit and merge to `develop` | Not done yet |

## 1. Setup and preparation

- Work was done on a new branch, `feature/task-6-items-notes`.
- Task 5 was complete and gave the pattern for the new APIs.
- The local `ProjectBrain` database in Docker was used, with Swagger as the test client.
- The existing Project `ownershiptest` was the main parent Project for tests. Its ID came from `GET /api/Projects`.
- `FakeCurrentUser` still returns one hardcoded user ID, because real authentication is not built yet.
- SQL logging stayed on so generated queries could be inspected.

Not part of this task: real authentication, pagination, Dashboard queries with Dapper and stored procedures, connecting React to the API, and importing localStorage data.

## 2. Endpoints and design decisions

### Items API

Base route: `/api/projects/{projectId}/items`

| UI action | HTTP method | Endpoint |
|---|---|---|
| Open Items tab, search and filter | GET | `/api/projects/{projectId}/items` with optional `search`, `status`, `type` |
| Open one Item | GET | `/api/projects/{projectId}/items/{itemId}` |
| Add Item | POST | `/api/projects/{projectId}/items` |
| Edit Item | PUT | `/api/projects/{projectId}/items/{itemId}` |
| Change Item status | PATCH | `/api/projects/{projectId}/items/{itemId}/status` |
| Delete Item | DELETE | `/api/projects/{projectId}/items/{itemId}` |

The GET-by-ID endpoint was added because `CreatedAtAction()` needs a single-resource GET to build the `Location` header. It also serves the edit form.

### Notes API

Base route: `/api/projects/{projectId}/notes`

| UI action | HTTP method | Endpoint |
|---|---|---|
| Open Notes tab and search | GET | `/api/projects/{projectId}/notes` with optional `search` |
| Open one Note | GET | `/api/projects/{projectId}/notes/{noteId}` |
| Add Note | POST | `/api/projects/{projectId}/notes` |
| Edit Note | PUT | `/api/projects/{projectId}/notes/{noteId}` |
| Delete Note | DELETE | `/api/projects/{projectId}/notes/{noteId}` |

### Design decisions

| Topic | Decision | Reason |
|---|---|---|
| Child write responses | Return `ItemResponse` or `NoteResponse` | The frontend can refetch the Project when it needs new counts and progress |
| PUT | Replaces all editable fields | A complete update of the resource |
| PATCH | Changes only Item Status | Separate operation for the status dropdown |
| Item order | `CreatedAt DESC` | Newest created Items first |
| Note order | `UpdatedAt DESC` | Newly created or edited Notes first |
| Progress | Computed in `vw_ProjectSummary` | Derived data, not stored, so it cannot go out of date |
| Ownership | Checked through the parent Project | Items and Notes have no `UserId` column |
| Missing parent Project | 404 | An inaccessible Project must not look like an empty one |
| Existing Project with no children | 200 with `[]` | An empty collection is a valid result |
| Missing child | 404 | The child must exist under the requested Project |
| Delete | Hard delete with cascade | Deleting a Project removes its Items and Notes |
| Search wildcards | Literal substring search | `%` and `_` are ordinary characters, not user-controlled patterns |
| Type, Status, Category matching | Strict and case-sensitive | Only the exact allowed values are accepted |
| Pagination | Not implemented | Not needed for the current scope |

Every child is reached through its Project route, even though each has its own GUID. For `GET /api/projects/{projectId}/items/{itemId}` the API checks that the Item exists, that it belongs to the supplied Project, and that the Project belongs to the current user. This stops an Item being read through another Project's URL.

## 3. Constants and validation

### Shared constants

`Constants/ItemType.cs` allows `idea`, `bug`, `research`, `refactor` and `feature`. `Constants/ItemStatus.cs` allows `captured`, `backlog`, `in-progress` and `done`. Each class has an `All` array. The existing `ProjectCategory` class is reused for Project Category.

The constants feed both the validation attributes and the EF Core check constraints, so the allowed values live in one place in the application. In `ItemConfiguration` the constraints `CK_Items_Type` and `CK_Items_Status` are built from `ItemType.All` and `ItemStatus.All`, with single quotes escaped. Changing the code from hardcoded strings to the constants made EF Core drop and recreate both check constraints in the next migration, even though the allowed values are the same. The constraints came back with the same values, so this was accepted. The Project Category check constraint uses `ProjectCategory.All` in the same way.

### Strict validation, no normalisation

The original plan was to accept `IDEA` and lowercase it in the service. The final decision was strict, case-sensitive validation instead, because the allowed values are part of the API contract.

| Value | Result |
|---|---|
| `idea` | Accepted |
| `IDEA` | Rejected, 400 |
| `done` | Accepted |
| `DONE` | Rejected, 400 |
| `Web App` | Accepted |
| `web app` | Rejected, 400 |

Three attributes do this: `AllowedItemTypeAttribute`, `AllowedItemStatusAttribute` and the existing `AllowedProjectCategoryAttribute`. Each inherits `ValidationAttribute`, overrides `IsValid()` and checks the value against the matching `All` collection. Email is still trimmed and lowercased, and titles are trimmed and must not be blank.

### Configurable `AllowEmpty`

The first version of the attributes let null and empty values pass, so that `[Required]` could reject them. That left a gap once Type and Status became optional in the create request. The attributes now have:

```csharp
public bool AllowEmpty { get; set; } = false;
```

By default null, empty and whitespace-only values are rejected. For optional GET filters the attribute is applied with `AllowEmpty = true`:

```csharp
[FromQuery, AllowedItemStatus(AllowEmpty = true)] string? status,
[FromQuery, AllowedItemType(AllowEmpty = true)] string? type,
```

The same applies to the Project Category filter. One attribute class therefore serves both required DTO fields and optional query filters.

### Query parameter validation issue

During Swagger testing, `?status=invalid` returned 200 with `[]` instead of 400. The attributes were only on the DTO properties, and the GET filters are separate controller parameters. Putting the same attributes on the action parameters fixed it.

| Request | Result |
|---|---|
| No filter | 200 |
| `?status=` | 200 |
| Valid filter | 200 with matching Items |
| Invalid filter | 400 |

## 4. DTOs

### Item DTOs

| DTO | Direction | Fields |
|---|---|---|
| `CreateItemRequest` | Request | Title, Type, Status, Details |
| `UpdateItemRequest` | Request | Title, Type, Status, Details |
| `ChangeItemStatusRequest` | Request | Status only |
| `ItemResponse` | Response | Id, ProjectId, Title, Type, Status, Details, CreatedAt, UpdatedAt |

Title is required with a maximum of 100 characters. Details is optional with a maximum of 1000. `ProjectId` and `UserId` are never accepted in a request body. One `ItemResponse` serves both a single Item and a list, so no separate list DTO was made.

### Note DTOs

| DTO | Direction | Fields |
|---|---|---|
| `CreateNoteRequest` | Request | Title, Body |
| `UpdateNoteRequest` | Request | Title, Body |
| `NoteResponse` | Response | Id, ProjectId, Title, Body, CreatedAt, UpdatedAt |

Title is required with a maximum of 100 characters. Body is optional with a maximum of 4000. The React form still allows 5000, so the decision was to change React to 4000 and keep the database as it is. The full Body is returned in the list because the UI shows a preview, so no summary DTO was added.

### Optional text and null handling

Description, Details and Body are `string?` in request DTOs and non-nullable `string` in response DTOs, because the database columns are `NOT NULL` with an empty-string default. The service converts null to an empty string before saving:

```csharp
Details = request.Details?.Trim() ?? string.Empty
```

Optional input does not mean a nullable column. `ProjectSummary.Description` was also changed to non-nullable `string`, and the redundant `!= null` check was removed from the Project search. This changed no database object, because `ProjectSummary` is a keyless model over the view.

Property initializers were added with `= string.Empty` to non-nullable strings in the Project DTOs as well, to match the Task 6 convention.

### Defaults on creation

| Layer | Type | Status |
|---|---|---|
| React UI | `idea` | `captured` |
| `CreateItemRequest` | `ItemType.Idea` | `ItemStatus.Captured` |
| SQL Server | `idea` | `captured` |

```csharp
[AllowedItemType]
public string? Type { get; set; } = ItemType.Idea;

[AllowedItemStatus]
public string? Status { get; set; } = ItemStatus.Captured;
```

The `?` makes the properties optional in the JSON contract and in Swagger. The initializer supplies the value when the property is omitted. An explicit `null`, empty or whitespace value replaces the initializer, and the attribute then rejects it. The service uses `request.Type!` and `request.Status!` and does not repeat the defaults.

| Client input | Result |
|---|---|
| Property omitted | Default applied |
| Explicit null | 400 |
| Empty or whitespace | 400 |
| Invalid value | 400 |
| Valid value | Accepted |

`UpdateItemRequest` keeps Type and Status required, because PUT replaces every editable field. `ChangeItemStatusRequest` keeps Status required.

The same design was applied to `CreateProjectRequest`: Category is `string?` with `= ProjectCategory.Other`, and `UpdateProjectRequest` still requires it. The migration `AddProjectCategoryDefault` adds the database default.

Defaults exist at three layers for three reasons. The UI default helps the user. The API default makes the API safe for clients other than React. The database default covers a direct SQL `INSERT` that leaves the column out. A database default does not replace an explicitly supplied null or empty string.

## 5. Repository layer

Created `IItemRepository`, `ItemRepository`, `INoteRepository` and `NoteRepository`, in the same style as `ProjectRepository`.

| Method | Purpose |
|---|---|
| `GetAllByProjectIdAsync` | Items (or Notes) of a Project with optional search and filters |
| `GetByIdAsync` | One child by child ID, Project ID and user ID, no tracking |
| `GetTrackedByIdAsync` | The same query, tracked, for changes |
| `Add` | Marks the entity as Added |
| `Delete` | Marks the entity as Deleted |
| `SaveChangesAsync` | Saves everything the context is tracking |

The list methods return `List<T>` without `?`, because `ToListAsync()` returns an empty list and never null. The single-record methods return `T?` because no match is possible.

### Ownership inside the query

```csharp
_context.Items.Where(i =>
    i.Id == itemId &&
    i.ProjectId == projectId &&
    i.Project.UserId == userId);
```

Items and Notes have no `UserId`, so the check goes through the `Project` navigation property. EF Core turns it into a SQL join. No `Include()` is needed, because `Include()` loads related data into the result, while a navigation property inside `Where()` only filters. No new SQL View was needed for Items or Notes.

Observations:

- `AsNoTracking()` is used for reads. Tracked queries are used for update and delete, and no `Update()` call is needed because changing a tracked entity is enough.
- Search uses `Contains()` on Title and Details (Items) or Title and Body (Notes). Details and Body are non-nullable, so no null check is needed.
- Filters are added to the `IQueryable` only when a value is supplied. SQL runs when `ToListAsync()` is called.
- The services still fetch the tracked parent Project separately, because they must change its `UpdatedAt`.

## 6. Service layer

Created `IItemService`, `ItemService`, `INoteService` and `NoteService`. The services get the user ID from `ICurrentUser`, and they return `null` or `false` for anything missing or not owned, so the controller can return 404.

`GetAllAsync` returns `List<T>?`. It returns `null` if the Project is missing or not owned, and an empty list if the Project exists but has no children. Project's own `GetAllAsync` stays non-nullable, because there is no parent to check.

| Method | Behaviour |
|---|---|
| `GetAllAsync` | Checks the Project, retrieves children, maps with an inline `Select()` |
| `GetByIdAsync` | One child through the ownership query, mapped with the helper |
| `CreateAsync` | Creates the child and updates the Project timestamp |
| `UpdateAsync` | Updates all editable fields and both timestamps |
| `ChangeStatusAsync` (Items) | Changes only Status, and only when it differs |
| `DeleteAsync` | Deletes the child and updates the Project timestamp |

Mapping follows the `ProjectService` pattern: inline `Select()` for a collection, and `MapToItemResponse()` or `MapToNoteResponse()` for single results reused in several methods. Project `CreateAsync` keeps inline mapping because it sets the aggregates to zero. Item and Note responses come straight from the entity, so unlike Project update they need no re-query after saving.

### Parent Project timestamp rules

| Operation | Child timestamp | Project `UpdatedAt` |
|---|---|---|
| Create Item or Note | `CreatedAt` and `UpdatedAt` set | Updated |
| Update Item or Note | `UpdatedAt` set | Updated |
| Change Item status | `UpdatedAt` set | Updated |
| Delete Item or Note | Child deleted | Updated |
| Pin or unpin Project | Not applicable | Not updated |

One `DateTime.UtcNow` value (`var now`) is reused where several timestamps must match. For delete, a single direct assignment is enough.

### Idempotent status change

The first version updated both timestamps on every PATCH, even when the status was already the requested one. A check was added after the null check:

```csharp
if (item.Status == request.Status)
{
    return MapToItemResponse(item);
}
```

If the status already matches, the service returns the Item, changes neither timestamp and does not call `SaveChangesAsync`.

### Shared DbContext

`ItemRepository`, `NoteRepository` and `ProjectRepository` get the same scoped `AppDbContext` within one request. The child and the Project are tracked by one change tracker, so a single `SaveChangesAsync()` saves both, normally in one transaction. It is called through the child repository only for code organisation.

## 7. Controller layer

`ItemsController` and `NotesController` follow `ProjectsController`: thin actions, `[ApiController]`, `[ProducesResponseType]` and a `CancellationToken` passed to the service. Routes are `api/projects/{projectId:guid}/items` and `api/projects/{projectId:guid}/notes`.

| Method | Items route | Success | Failure |
|---|---|---|---|
| GET | `/items` | 200 | 400, 404 |
| GET | `/items/{itemId}` | 200 | 404 |
| POST | `/items` | 201 | 400, 404 |
| PUT | `/items/{itemId}` | 200 | 400, 404 |
| PATCH | `/items/{itemId}/status` | 200 | 400, 404 |
| DELETE | `/items/{itemId}` | 204 | 404 |

Notes use the same pattern without the PATCH action. Both POST actions return `CreatedAtAction(nameof(GetById), new { projectId, itemId = item.Id }, item)`, which gives 201, the body and a `Location` header. `[ApiController]` turns invalid DTOs into 400 without manual `ModelState` checks.

Registrations added to `Program.cs`:

```csharp
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<INoteRepository, NoteRepository>();
builder.Services.AddScoped<INoteService, NoteService>();
```

## 8. UTC DateTime handling

JSON timestamps first came back without a `Z`, for example `"createdAt": "2026-12-18T06:36:22.231"`. SQL Server `datetime2` stores no time zone or `DateTimeKind`, so EF Core returned the values as `Unspecified`, even though the application writes UTC (`DateTime.UtcNow` and `SYSUTCDATETIME()`).

A global value converter was added in `AppDbContext.OnModelCreating()` and applied to every non-nullable `DateTime` property:

```csharp
var utcConverter = new ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc)
);
```

Writing passes the value through unchanged. Reading marks it as UTC. `SpecifyKind` does not shift the time, so this is correct only because every stored value is UTC. After the change the JSON shows `"2026-12-18T06:36:22.231Z"`. No migration was needed. The converter does not cover nullable `DateTime?` properties, and none were checked.

## 9. Timestamp consistency on creation

Before the change, the Project `UpdatedAt` came from C# and the new Item or Note timestamps came from the SQL default, so they could differ slightly. Creation now uses one value for the child `CreatedAt`, the child `UpdatedAt` and the Project `UpdatedAt`. The database defaults stay for direct inserts.

A manual Item creation showed:

```text
Item:    "createdAt": "2026-12-18T07:21:13.2722873Z", "updatedAt": "2026-12-18T07:21:13.2722873Z"
Project: "updatedAt": "2026-12-18T07:21:13.272Z"
```

The Item response comes from the tracked entity in memory with full precision. The Project response comes from the view at `datetime2(3)` precision. They match at database precision. Truncating ticks in code was considered and not added, to keep the code simple.

## 10. Search behaviour

Search uses literal substring matching. `%` and `_` are ordinary characters, and users cannot supply SQL wildcard patterns. EF Core's SQL Server provider escapes `%`, `_` and `[` when it turns `string.Contains()` into a `LIKE` query, so the repositories do no manual escaping. Escaping here means telling SQL Server to treat a wildcard character as plain text. A search for `100%` finds the text `100%`, not everything starting with `100`. Pagination is not implemented.

## 11. Project progress and counts

No new progress endpoint was made. `vw_ProjectSummary` and the `ProjectSummary` model already give `TotalItems`, the four status counts, `Progress` and `TotalNotes`. Progress is `CompletedCount / TotalItems * 100`, and zero when there are no Items. Items in every status, including `captured`, count in `TotalItems`.

Manual check: with one `done` Item and one `captured` Item, progress was 50. After deleting the `done` Item the Project returned:

```json
{
  "totalItems": 1,
  "capturedCount": 1,
  "backlogCount": 0,
  "inProgressCount": 0,
  "completedCount": 0,
  "progress": 0,
  "totalNotes": 3
}
```

## 12. Manual testing in Swagger

### Items

| Test | Expected | Result |
|---|---|---|
| List Items for a Project with none | 200, `[]` | Passed |
| Create Item | 201 with body and `Location` | Passed |
| Get created Item | 200 | Passed |
| List after creation | New Item appears | Passed |
| Update Item | 200, new values and timestamps | Passed |
| Change status | 200, only Status changes | Passed |
| Same status sent twice | 200, no timestamp change | Passed |
| Search by Title or Details | Matching results | Passed |
| Search with no match | 200, `[]` | Passed |
| Filter by Status and Type | Matching results | Passed |
| Invalid Status or Type filter | 400 | Passed after the query validation fix |
| Delete, then GET | 204, then 404 | Passed |

### Notes

| Test | Expected | Result |
|---|---|---|
| List Notes for a Project with none | 200, `[]` | Passed |
| Create Note | 201 with body and `Location` | Passed |
| Get created Note | 200 | Passed |
| List order | `UpdatedAt DESC` | Passed |
| Update Note | 200, new values and timestamps | Passed |
| Search by Title or Body | Matching results | Passed |
| Search with no match | 200, `[]` | Passed |
| Body over 4000 characters | 400 | Passed |
| Body of exactly 4000 characters | 201 | Passed |
| Body omitted or null | 201, empty string stored | Passed |
| Delete, then GET | 204, then 404 | Passed |

### Validation and defaults

- Empty Title, Title over 100 characters, invalid Type, invalid Status and Details over 1000 characters all gave 400.
- Uppercase Type and Status gave 400.
- Type and Status omitted on create gave `idea` and `captured`. Category omitted on Project create gave `Other`.
- Explicit null, empty and whitespace values gave 400 for Type, Status and Category.
- Item Details null was accepted and stored as an empty string.
- Optional filters (`?status=`, `?type=`, `?category=`) gave 200. Invalid filters gave 400.

### Ownership and resources

| Test | Expected | Result |
|---|---|---|
| Nonexistent Project ID on GET Items, GET Notes, POST Item, POST Note | 404 | Passed |
| Nonexistent Item ID or Note ID | 404 | Passed |
| Real Item or Note ID through another Project's URL | 404 | Passed |
| Second user accessing the first user's Project data | 404 | Passed |

The second-user test temporarily changed `FakeCurrentUser` to a second user's ID and tried the Items and Notes endpoints. The original ID was restored afterwards.

### Database and behaviour checks

- Project `UpdatedAt` changed on every Item and Note create, update, status change and delete. It did not change on pin or unpin.
- Item and Note `CreatedAt` stayed the same on update. `UpdatedAt` changed.
- A temporary Project with Items and Notes was deleted, and SQL Server showed the children removed.
- SQL logs were checked on the list endpoints. Search and filters ran in the database, and no N+1 queries were seen.

## 13. Problems met and what they taught

- **Invalid filters returned 200 with `[]`.** The custom attributes were only on DTO properties. Fix: apply them to the GET action parameters. Lesson: validation runs only where the attribute is applied, so each place a value enters the API needs it.
- **One attribute had to serve required fields and optional filters.** Fix: add `AllowEmpty`, default `false`, and set it to `true` only on optional query parameters. Lesson: configurable attributes avoid duplicate validation classes.
- **Defaults depended on the React form.** Another client could omit the fields. Fix: property initializers in the create DTOs and database defaults. Lesson: API behaviour must not depend only on the frontend.
- **Swagger showed Type and Status as required.** Fix: `string?` with an initializer and no `[Required]`, relying on the custom attribute to reject null and empty. Lesson: `string` with nullable reference types enabled can be treated as required, while `string?` marks the input optional.
- **Item and Project timestamps differed in digits and source.** Fix: one `now` value reused. Lesson: two timestamp sources for one operation are not guaranteed to match.
- **JSON dates had no `Z`.** Cause: `datetime2` keeps no `DateTimeKind`. Fix: global UTC converter. Lesson: creating UTC values and reading them back as UTC are separate jobs.
- **Repeated status changes moved timestamps.** Fix: return early when the status already matches. Lesson: a repeated request should not change state.
- **A missing Project looked the same as an empty list.** Fix: check Project ownership first and return `null` for the missing case. Lesson: 404 and an empty collection mean different things.
- **A migration recreated both check constraints after the move to constants.** Cause: EF Core saw a changed constraint expression, such as `[Type]` with brackets, even though the values were identical. Lesson: read every migration before applying it.

## 14. Concepts learned

1. **Nested resources.** An Item or Note is reached through its parent Project, so the URL itself carries the ownership context.
2. **Ownership through navigation properties.** `i.Project.UserId` in a `Where()` becomes a SQL join with no `Include()`.
3. **`Include()` versus filtering.** `Include()` loads related data. A navigation property inside a LINQ condition only filters.
4. **`IQueryable` and deferred execution.** A query can be built up step by step and runs only at `ToListAsync()`, `FirstOrDefaultAsync()` and similar calls.
5. **Query provider.** The EF Core SQL Server provider turns the LINQ expression into SQL. `AsQueryable()` on a normal list uses an in-memory provider and creates no SQL.
6. **Tracked and no-tracking queries.** Reads use `AsNoTracking()`. Changes need tracked entities.
7. **Return types.** `List<T>` is always a list, possibly empty. `T?` means no match is possible.
8. **Optional versus nullable.** Optional means the client may omit the property. Nullable means the value may be null. They are separate questions.
9. **Property initializers.** An omitted JSON property keeps its initializer. An explicit null replaces it.
10. **`string.Empty` and `null!`.** Compiler help only, not validation.
11. **Custom validation attributes.** Inherit `ValidationAttribute`, override `IsValid()`, return a `ValidationResult`. Reusable on DTO properties and query parameters.
12. **API, UI and database defaults.** Three layers, each protecting a different entry point.
13. **PUT and PATCH.** Full update of editable fields versus a status-only change.
14. **`CreatedAtAction`.** Returns 201 and a `Location` header pointing to the GET-by-ID endpoint.
15. **Scoped lifetime and one `SaveChangesAsync()`.** Repositories share one context per request, so one save covers all tracked changes.
16. **Idempotency.** Repeating an operation leaves the same final state and no extra changes.
17. **`datetime2`, `DateTimeKind` and `SpecifyKind`.** The database stores no UTC marker, so a converter restores it without changing the time.
18. **LINQ `Contains()` and `LIKE` escaping.** Wildcard characters in the search text are escaped, so search stays literal.
19. **N+1 queries.** One extra query per returned row. SQL logs show whether it happens.
20. **`CancellationToken`.** Passed from the controller through the service and repository to every asynchronous EF Core call.
21. **Derived data.** Progress is calculated in the view instead of stored.
22. **Cascade delete.** The foreign key rule removes child rows when the Project is deleted.

## 15. Decisions

- The Task 5 Controller, Service and Repository architecture is reused.
- Items and Notes are always accessed through their parent Project, and ownership uses the child ID, Project ID and user ID.
- `UserId` comes from `ICurrentUser`, never from the request. `FakeCurrentUser` stays until authentication is built.
- Shared constants drive both validation and the check constraints.
- Type, Status and Category validation is strict and case-sensitive.
- Create requests default Type, Status and Category in the DTO. Update and status requests require their fields. The database keeps its defaults.
- Optional GET filters use `AllowEmpty = true`.
- Item and Note writes update the Project `UpdatedAt`. Pin does not.
- One timestamp value is reused when related timestamps must match.
- Search is literal substring matching.
- Items are ordered by `CreatedAt DESC` and Notes by `UpdatedAt DESC`.
- No separate progress endpoint, note summary DTO or Item and Note SQL View.
- Pagination, authentication and React integration are outside this task.

## 16. What this task proves, and what it does not

- The Items and Notes endpoints work through the controller, service, repository, EF Core and SQL Server layers on the local database.
- CRUD, search, filtering, validation, defaults, wrong-parent access and second-user access were tested through Swagger.
- Timestamps, idempotent status change, Project progress and cascade deletion were checked on real records.
- Ownership was tested with `FakeCurrentUser` and two test users. This does not prove real authentication, because there is none yet.
- Manual testing does not replace automated tests. No xUnit tests exist yet, so there is no regression protection.
- A forced mid-request cancellation was not tested. Only token propagation in the code was checked.
- The hosted MonsterASP.NET database has not received the new migrations, so nothing here proves the hosted behaviour.
- React is not connected to the API.

## 17. Architecture

```text
                    React frontend
                 (not connected yet)
                          |
                          v
            ItemsController / NotesController
                          |
                          v
              ItemService / NoteService
                          |
          +---------------+---------------+
          |                               |
          v                               v
  ItemRepository / NoteRepository   ProjectRepository
          |                               |
          +---------------+---------------+
                          |
                          v
                    AppDbContext (EF Core)
                          |
                          v
        Users / Projects / Items / Notes
                          |
                          v
              dbo.vw_ProjectSummary
         (Project counts and progress)
```

`ItemService` and `NoteService` also use `ProjectRepository` to check the parent and to get the tracked Project for timestamp updates. All repositories share one `AppDbContext` per request.

## Open items

1. **Apply the new migrations to the hosted database.** `AddDefaultItemType` and `AddProjectCategoryDefault` are applied locally. The hosted database still needs them, using the Remote access string and a temporary `ConnectionStrings__Default` variable as in Task 4.
2. **React integration.** Connect the Items and Notes screens to the endpoints.
3. **Align React length limits.** Set the Note Body limit to 4000 and the Item Details limit to 1000 before connecting the UI.
4. **Authentication.** Replace `FakeCurrentUser` with the user ID from JWT claims.
5. **Automated tests.** Add xUnit unit and integration tests, including regression coverage for the behaviour tested by hand here.
6. **GitHub Actions CI.** Add a build workflow, then a test step once a test project exists. It was proposed but not set up in this task.
7. **Retarget to .NET 10.** The API targets .NET 9, whose support ended on 10 November 2026. The CI workflow SDK version should change at the same time.
8. **Nullable `DateTime` properties.** The UTC converter covers only non-nullable `DateTime`. Check whether any nullable `DateTime?` property exists.
9. **Review and commit.** Check `git status` and the diff, confirm no secrets or `.pubxml` files are included, commit Task 6 on `feature/task-6-items-notes` and merge to `develop`.
10. **Carried forward from Task 4.** Default constraint names are still generated by EF Core, remote access on the host should be turned off when not migrating, the public `/health/db` endpoint needs a decision, a limited SQL login should replace the owner account for the API, and collation on Docker and the host should be compared. The Task 4 item to add constants for Type and Status is now resolved for Items by this task.

## Conclusion

Task 6 added the Items and Notes APIs on top of the Task 5 architecture, with nested routes, ownership checks through the parent Project, strict validation, defaults at three layers, UTC timestamps, consistent parent and child timestamps and idempotent status changes. Swagger testing confirmed the expected responses and database behaviour, including second-user access and cascade deletion. The main limits are that testing was manual and local, authentication is still a fake user, the hosted database does not have the new migrations yet, and React is not connected.

**Status: completed. Next: Task 7, Authentication and replacing FakeCurrentUser with the authenticated user's ID.**
