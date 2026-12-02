# Project Brain API: Task 4 – EF Core Entities, Configurations & Migrations

**Author:** Reshma Biju  
**Started:** 1 December 2026 · **Completed:** 2 December 2026  
**Status:** Completed (Task 4)  
**Technology:** ASP.NET Core Web API (.NET 9), EF Core 9.0.10, SQL Server, Docker, SSMS, MonsterASP.NET

## Summary

The four tables designed in Task 2 (Users, Projects, Items and Notes) are now represented in C# as entity classes, mapped to SQL Server with Fluent API configuration classes, and created by an EF Core migration called `InitialCreate`. The first migration that was generated ignored most of the Fluent API rules (`nvarchar(max)` columns, no check constraints, no unique email index), so it was removed and regenerated before anything was applied. The corrected migration was compared with `schema-design.md`, applied to the local Docker database, and then applied to the hosted MonsterASP.NET database. The hosted run first failed with a connection timeout, which was traced to an environment variable named with the wrong key. The deployed `/health/db` endpoint returned a healthy response afterwards. The column, default, index and check-constraint queries on the local database, the schema checks on the hosted database and the rule-breaking tests from Task 2 are still to be recorded.

## Results at a glance

| Check | Result |
|---|---|
| Feature branch `feature/task-4-ef-core` created | Done |
| EF Core packages and `dotnet-ef` tool installed (all 9.0.10) | Done |
| Four entity classes with navigation properties | Done |
| `AppDbContext` created and registered with `AddDbContext()` | Done |
| Four Fluent API configuration classes | Done |
| First migration generated | Generated, but Fluent API rules were missing. Removed and regenerated |
| Regenerated migration reviewed against `schema-design.md` | Matches, apart from the differences in section 6 |
| Migration applied to local Docker `ProjectBrain` database | Done. Four tables and `__EFMigrationsHistory` seen in SSMS |
| Foreign key and cascade query on local database | Ran after fixing a query error. |
| Column, default, index and check-constraint queries on local database | Done |
| Migration applied to hosted MonsterASP.NET database | Done, after fixing the environment variable key |
| Tables checked in SSMS on the hosted database | Done |
| Deployed `GET /health/db` after the hosted migration | Healthy response |
| Schema-design rule checks (duplicate email, bad status and so on) | Not run yet |

## 1. Setup and preparation

### Branch and packages

- Work was done on a new branch, `feature/task-4-ef-core`, created from `develop`, so the stable branches stay untouched.
- Two NuGet packages were added to the API project, both at the same version: `Microsoft.EntityFrameworkCore.SqlServer` 9.0.10 and `Microsoft.EntityFrameworkCore.Design` 9.0.10.
- The SQL Server provider already brings in the core EF Core package, so no separate `Microsoft.EntityFrameworkCore` reference was added.
- `Microsoft.EntityFrameworkCore.Tools` (the Package Manager Console commands used in the Employee Management project) was not installed. This project uses the .NET CLI instead.

```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.0.10
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.0.10
dotnet tool install --global dotnet-ef --version 9.0.10
dotnet ef --version
```

The first `dotnet ef` call failed with "Could not execute because the specified command or file was not found". The .NET SDK gives the general `dotnet` command, but `dotnet ef` comes from the separate `dotnet-ef` tool, which has to be installed once on the machine.

### Which database to use

- The plan first suggested a separate `ProjectBrain_ef` database, in case the hand-written script had already created tables in `ProjectBrain`.
- `ProjectBrain` in Docker was still empty, and `schema-design.md` was only a design document, so the existing database was reused. No second database was created.
- Before running anything, the local connection string in User Secrets was checked to confirm it points to `ProjectBrain`, and SSMS was used to confirm the database had no tables.

### Folders not visible in Visual Studio

Renaming a new folder to `Entities` failed because that name "conflicts with an existing file or folder". File Explorer showed that `Data`, `DTOs`, `Entities`, `Middleware`, `Repositories` and `Services` already existed on disk, but Solution Explorer was not showing them. This is a Solution Explorer view issue, not a Git or project problem. The fix is to use **Show All Files**, include the folders in the project if they are greyed out, or reload the project. Git tracks files, not empty folders, so nothing needed committing for the folders themselves.

## 2. Entity classes

Four classes were created in the `Entities` folder. Each one maps to one table.

| Entity | Maps to | Key properties | Navigation properties |
|---|---|---|---|
| `User` | `dbo.Users` | `Id`, `Name`, `Email`, `PasswordHash`, `CreatedAt` | `Projects` (collection) |
| `Project` | `dbo.Projects` | `Id`, `UserId`, `Name`, `Description`, `Category`, `IsPinned`, `CreatedAt`, `UpdatedAt` | `User`, `Items`, `Notes` |
| `Item` | `dbo.Items` | `Id`, `ProjectId`, `Title`, `Type`, `Status`, `Details`, `CreatedAt`, `UpdatedAt` | `Project` |
| `Note` | `dbo.Notes` | `Id`, `ProjectId`, `Title`, `Body`, `CreatedAt`, `UpdatedAt` | `Project` |

The type mapping used: `UNIQUEIDENTIFIER` to `Guid`, `NVARCHAR` to `string`, `BIT` to `bool`, `DATETIME2` to `DateTime`. `Item` and `Note` have no `UserId`, as decided in the schema design. Ownership is checked through the project.

```csharp
public class Project
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }                 // foreign key value
    public string Name { get; set; } = string.Empty;
    // ...other properties...
    public User User { get; set; } = null!;          // navigation to the owner
    public ICollection<Item> Items { get; set; } = new List<Item>();
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}
```

### Observations

- An **entity class** describes the structure, an object of that class is one row, and the table stores many rows. A keyless entity type (a class for a query result or a view, with no primary key) also exists in EF Core, but none is needed here.
- A foreign key and a navigation property do different jobs. `UserId` stores the GUID in the database. `User` lets C# reach the related object (`project.User.Name`). A collection such as `user.Projects` is a list, so it is looped over, not read with `.Name` directly.
- `= string.Empty` is only a C# initial value that keeps the compiler quiet when `<Nullable>enable</Nullable>` is on. It does not replace SQL `NOT NULL`, and it does not stop code from assigning `null` later.
- `""` passes `NOT NULL`, `null` does not. A blank name is still not a valid name, so the API must validate input separately.
- `= null!` on a navigation property only silences the warning. It does not load anything. `project.User` stays `null` unless the query uses `Include(p => p.User)`.
- `Guid`, `DateTime` and `bool` already have CLR default values (`Guid.Empty`, `DateTime.MinValue`, `false`). A `string` defaults to `null`, which is why strings get an initializer.
- C# defaults and SQL defaults are separate. The SQL defaults from the schema are configured in Fluent API, not copied into the classes.
- `Type` and `Status` stay as strings for now. A constants class (for example `ItemStatus.InProgress = "in-progress"`) can be added later so the strings are not typed all over the code.
- `User` first had no `Projects` collection, so the relationship was configured as `.WithMany()`. After the collection was added, the configuration was changed to `.WithMany(u => u.Projects)`. No database change was needed, because the foreign key is still `Projects.UserId`.

## 3. AppDbContext and registration

`AppDbContext` in `Data/AppDbContext.cs` inherits from `DbContext`. It has four `DbSet` properties and a constructor that takes `DbContextOptions<AppDbContext>` and passes it to `base(options)`.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Finds and applies every IEntityTypeConfiguration<T> class in this assembly.
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
```

In `Program.cs` the context is registered with `AddDbContext<AppDbContext>()` and `UseSqlServer()`, reading `GetConnectionString("Default")`. The key is `Default`, the same key used in Task 3. `AddDbContext()` registers the context as **Scoped**.

### Observations

- Two ways to register configurations were tried: `ApplyConfiguration(new UserConfiguration())` for each class, and `ApplyConfigurationsFromAssembly()`. The assembly scan was kept, so a new configuration class is picked up without editing `AppDbContext`. The `using ProjectBrain.Api.Data.Configurations;` line is no longer needed. Use one approach, not both.
- **Scoped** means one `DbContext` per HTTP request. A shared context would share one change tracker between users, and `DbContext` is not thread-safe, so two parallel queries on one instance (for example `Task.WhenAll` over two `ToListAsync()` calls) can throw. Separate contexts still reuse physical connections through connection pooling.
- **Change tracking:** EF Core keeps the objects it loaded, notices property changes, and builds the `UPDATE` when `SaveChangesAsync()` runs. It does not run SQL at the moment a property is changed.
- Dependency injection supplies `AppDbContext` to services through their constructor. The code never calls `new AppDbContext()`.

## 4. Fluent API configuration

One configuration class per entity was created in `Data/Configurations`: `UserConfiguration`, `ProjectConfiguration`, `ItemConfiguration` and `NoteConfiguration`. Each implements `IEntityTypeConfiguration<T>` and writes its rules inside `Configure(EntityTypeBuilder<T> builder)`.

### How the pieces fit

- **Fluent API** is the approach: configuring the mapping with chained EF Core methods such as `Property().HasMaxLength(60).IsRequired()`.
- **`IEntityTypeConfiguration<T>`** is the interface that gives the class its shape, and **`EntityTypeBuilder<T>`** is the EF Core class whose object (`builder`) carries the methods.
- EF Core creates the builder and passes it to `Configure()` while it builds the model. Dependency injection is not involved, and the code never creates the builder.
- Data Annotations (used in the Employee Management project) do the same job with attributes on the entity. Fluent API was chosen here to keep the entity classes clean and because it supports more detail.
- EF Core still applies conventions where nothing is configured, which is why unconfigured strings became `nvarchar(max)`.

### What was configured

| Area | Configuration |
|---|---|
| Tables | `ToTable("Users", "dbo")` and so on |
| Primary keys | `PK_Users`, `PK_Projects`, `PK_Items`, `PK_Notes` |
| Lengths | Users: Name 60, Email 256, PasswordHash 256. Projects: Name 60, Description 200, Category 30. Items: Title 100, Type 20, Status 20, Details 1000. Notes: Title 100, Body 4000 |
| Timestamps | `HasPrecision(3)` and `HasDefaultValueSql("SYSUTCDATETIME()")` |
| Other defaults | `Description` empty string, `IsPinned` false, `Items.Status` `captured`, `Items.Details` empty string, `Notes.Body` empty string |
| Foreign keys | `FK_Projects_Users`, `FK_Items_Projects`, `FK_Notes_Projects`, all `DeleteBehavior.Cascade` |
| Check constraints | `CK_Projects_Category`, `CK_Items_Type`, `CK_Items_Status` |
| Indexes | `UX_Users_Email` (unique), `IX_Projects_User_Pinned_Updated`, `IX_Projects_User_Created`, `IX_Items_ProjectId`, `IX_Notes_ProjectId` |

```csharp
builder.HasOne(p => p.User)
    .WithMany(u => u.Projects)
    .HasForeignKey(p => p.UserId)
    .OnDelete(DeleteBehavior.Cascade)
    .HasConstraintName("FK_Projects_Users");

builder.HasIndex(p => new { p.UserId, p.IsPinned, p.UpdatedAt })
    .IsDescending(false, true, true)
    .HasDatabaseName("IX_Projects_User_Pinned_Updated");
```

### Observations

- `IX_Projects_User_Created` (`UserId`, `CreatedAt` descending) is the index added for the Projects list order decided under open item R8 in the schema design. It is the fifth index, beyond the four listed in Step 8.
- A SQL default is only used when an `INSERT` leaves the column out. EF Core may send the C# value explicitly, so the default and the C# value are two separate things.
- `UpdatedAt` has a default for the insert only. Nothing updates it later, so the service layer must set it on every change to an item, note or project.
- **Cascade delete** is a relationship rule, not a feature. The app has no delete-account feature, but the rule is kept so that deleting a project removes its items and notes in one statement, and a user deleted by any route does not leave orphaned projects. The other option, `NoAction`, would block deleting a user who still has projects. Because items and notes carry no `UserId`, there is only one cascade path, which avoids the "multiple cascade paths" error SQL Server raises.
- Category, Type and Status values now live in two places (the check constraints and the React `categories.js`). They must stay in sync, and the API should still normalize `Type` and `Status` to lowercase.

### Decision: where GUIDs are generated

- Plan: keep both EF Core's client-side sequential GUID generator and `DEFAULT NEWSEQUENTIALID()` in the database.
- Final choice: EF Core only. All writes go through the API, and two generation paths are not needed. When the entity is added to the context, EF Core assigns `Id` before `SaveChangesAsync()`, so the ID is known before the row is saved, which helps when creating parent and child records together.
- All four `HasDefaultValueSql("NEWSEQUENTIALID()")` lines were removed. No `.ValueGeneratedOnAdd()` call is needed, because the SQL Server provider treats a `Guid` key this way by convention. The model files still show `ValueGeneratedOnAdd()`, which means "value is generated when the row is added", not "a database default exists".
- `schema-design.md` should be updated to match: remove `DF_*_Id` and `NEWSEQUENTIALID()` from the four tables, and add a note that GUIDs are generated by EF Core.

## 5. Generating the initial migration

```bash
dotnet ef migrations add InitialCreate
```

A migration build does not need the database to be running. Three files appear in `Migrations/` (the Designer file may be nested under `InitialCreate.cs` in Solution Explorer):

| File | What it holds |
|---|---|
| `<timestamp>_InitialCreate.cs` | `Up()` creates the tables, indexes and constraints. `Down()` reverses them |
| `<timestamp>_InitialCreate.Designer.cs` | The model as it was when this migration was made |
| `AppDbContextModelSnapshot.cs` | The latest model, used as the baseline for the next migration |

The generated files should not be edited by hand.

### The first migration was wrong

| Rule | Expected | First migration |
|---|---|---|
| String columns | `nvarchar(60)`, `nvarchar(256)` and so on | `nvarchar(max)` |
| `CreatedAt` | `datetime2(3)` | `datetime2` |
| Defaults for `Description` and `IsPinned` | present | missing |
| Check constraints, unique email index, custom index names and sort order | present | missing |

The migration had not been applied, so it was safe to remove (`dotnet ef migrations remove`) and regenerate. The cause was that the Fluent API classes had not been applied to the model when the first migration was generated. The exact moment this went wrong is not recorded. It is most likely that the migration was generated before `OnModelCreating()` with the configuration call was in place. After the context was updated and the migration regenerated, the length, precision, default, constraint and index rules all appeared.

### Observations

- The **EF Core model** says what the database should look like. **Migration code** says what to change. The **snapshot** is the model EF Core remembers.
- `migrations add` compares the current model with the **previous snapshot** (an empty model for the first migration). It does not look at the live database, so the snapshot cannot detect someone changing a table by hand.
- Generating a migration creates no tables. Only `dotnet ef database update` changes the database.
- Reading the migration before applying it is what caught the problem. A migration should never be applied unchecked.

## 6. Migration compared with `schema-design.md`

The generated SQL script (`dotnet ef migrations script`) was compared with the hand-written schema. All four tables, the lengths, `datetime2(3)`, timestamp defaults, the other defaults, three foreign keys with cascade delete, three check constraints, five indexes and the unique email rule match. The differences are:

| Area | `schema-design.md` | EF Core script | Meaning |
|---|---|---|---|
| GUID default | `DEFAULT NEWSEQUENTIALID()` | none | Intended. Decision in section 4 |
| Primary key | `PRIMARY KEY CLUSTERED` | `PRIMARY KEY` | Same result. A primary key is clustered by default |
| Default constraint names | named, for example `DF_Projects_IsPinned` | unnamed, so SQL Server invents the names | Same behaviour, but the Step 7 naming rule is not met for defaults |
| String defaults | `DEFAULT ''` | `DEFAULT N''` | Equivalent. `N` marks a Unicode literal |
| Boolean default | `DEFAULT 0` | `DEFAULT CAST(0 AS bit)` | Equivalent |
| `CREATE DATABASE` | present | absent | Migrations create tables, not the database |
| Migration history | none | `__EFMigrationsHistory` table | Added by EF Core to record applied migrations |

## 7. Local database

`dotnet ef database update` was run against the Docker database. SSMS showed `dbo.Users`, `dbo.Projects`, `dbo.Items`, `dbo.Notes` and `dbo.__EFMigrationsHistory` under `ProjectBrain`. The history table records which migrations have run.

Five verification queries were prepared for SSMS: columns with types, lengths and nullability (`INFORMATION_SCHEMA.COLUMNS`), default constraints, foreign keys with delete action, indexes, and check constraints.

The foreign key query first failed with `Conversion failed when converting the nvarchar value 'dbo' to data type int`. It wrapped `OBJECT_SCHEMA_NAME()` (which already returns the schema name as text) inside `SCHEMA_NAME()` (which expects a number). The fix:

```sql
SELECT fk.name AS ForeignKeyName,
       OBJECT_NAME(fk.parent_object_id) AS ChildTable,
       OBJECT_NAME(fk.referenced_object_id) AS ParentTable,
       fk.delete_referential_action_desc AS DeleteAction
FROM sys.foreign_keys fk
WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = 'dbo';
```

## 8. Hosted database (MonsterASP.NET)

### Preparation

- The hosted database already existed and had 0 tables. Its name is different from `ProjectBrain`, which does not matter, because EF Core applies the migration to whatever database the connection string names.
- Remote access was disabled, so it was switched on in the panel. The panel's own connection test then succeeded in under 200 ms.
- The **Remote access** connection string is for tools on the laptop (SSMS and `dotnet ef`). The deployed API uses the **Local access** string, as set up in Task 3.

### The timeout and its cause

The first `dotnet ef database update` against the host failed with a TCP error: "The wait operation timed out". These checks were made:

- `Test-NetConnection <host> -Port 1433` returned `TcpTestSucceeded: True`, so the port was reachable.
- SSMS connected to the same database, so the login and server were fine.
- The panel's Automated Security Protection showed a temporarily blocked IPv4 address. Whether that address was this connection, and whether it caused any failure, was not confirmed. SSMS worked, so it was not the cause of the migration failure.
- Printing the environment variable showed nothing, which was the clue that the variable was not what the app was reading.

The cause was a key mismatch. The app reads `ConnectionStrings:Default`, but the variable had been set as `ConnectionStrings__DefaultConnection`. A different key does not override anything, so EF Core did not use the hosted string. Setting the right name fixed it, with no change to `Program.cs` or `appsettings.json`:

```powershell
$env:ConnectionStrings__Default = "<remote-access-connection-string>"
dotnet ef database update
Remove-Item Env:ConnectionStrings__Default
```

### Observations

- Configuration providers are layered. The later source wins when the key is the same: `appsettings.json`, then `appsettings.{Environment}.json`, then User Secrets (Development only), then environment variables, then command-line arguments. An empty `Default` in `appsettings.json` is only a placeholder.
- In an environment variable name, `__` stands for `:`, because the colon is not reliable in variable names across systems.
- `$env:NAME = "value"` lasts only for the current PowerShell process and its child processes, such as `dotnet ef`. It is lost when the terminal closes. The `SetEnvironmentVariable(..., "User")` form would persist it, and was not used. The variable on MonsterASP.NET is a separate, persistent hosting setting.
- User Secrets are not environment variables. They are a Development-only provider, and here they hold the local Docker string.
- Credentials were never written into `appsettings.json` or committed to Git. The real host, database name and user are kept private.

## 9. Deployed API check

The published `appsettings.json` on the host contains `"Default": ""`. That is expected, because the real string comes from the website's environment variable. After the hosted migration, `GET /health/db` on the deployed API returned a healthy response.

## 10. Problems met and what they taught

- **`dotnet ef` not recognised.** The SDK does not include the EF tool. Install `dotnet-ef` separately. Lesson: the project packages (`Design`) and the machine tool (`dotnet-ef`) are two different things.
- **Folder rename conflict, folders missing in Solution Explorer.** The folders existed on disk but the view was stale. Fix: Show All Files, Include In Project, or reload. Lesson: check File Explorer before assuming a folder is missing.
- **First migration ignored the Fluent API rules.** `nvarchar(max)` columns, no check constraints, no unique index. Fix: confirm `OnModelCreating()` applies the configurations, remove the unapplied migration, regenerate. Lesson: read the migration before applying it.
- **`Conversion failed ... 'dbo' to data type int`.** `SCHEMA_NAME()` was wrapped around `OBJECT_SCHEMA_NAME()`. Fix: use `OBJECT_SCHEMA_NAME()` alone. Lesson: check what a function returns before nesting it.
- **Hosted migration timed out while SSMS worked.** The variable key `DefaultConnection` did not match the key `Default`. Fix: `ConnectionStrings__Default`. Lesson: a connection problem is not always a network problem, so confirm which connection string the tool is actually using.
- **Earlier suggestions did not match the real code.** The key name `DefaultConnection` was suggested in setup steps, while the project had used `Default` since Task 3. Lesson: copy names from the actual code and configuration, not from memory or examples.

## 11. Concepts learned

1. **Entity class, entity object, table.** A class describes the structure, an object is one row, and the table holds many rows.
2. **Entity, DTO and model.** Entities are stored data. DTOs are the shapes sent to or from the frontend. "Model" is the broader word.
3. **Keyless entity type.** A class without a primary key for a query result or a view. Not needed in this task.
4. **Foreign key and navigation property.** One stores the relationship in the database, the other makes it easy to use in C#.
5. **`Include()`.** Loads related data when it is needed. A navigation property is not filled in automatically.
6. **Nullable reference types, `string.Empty` and `null!`.** Compiler help only. Neither changes what the database enforces.
7. **C# defaults versus SQL defaults versus validation.** Three separate layers, each with its own job.
8. **`DbContext` and `DbSet`.** The context is the session with the database. Each `DbSet` is the entry point for one entity.
9. **Scoped lifetime.** One context per request, which keeps change tracking separate and avoids parallel use of one instance.
10. **Change tracking.** EF Core detects changes when `SaveChangesAsync()` runs and generates the SQL.
11. **Fluent API, `IEntityTypeConfiguration<T>` and `EntityTypeBuilder<T>`.** Mapping rules in code, in per-entity classes, using a builder that EF Core supplies.
12. **Data Annotations versus Fluent API.** Two ways to configure the same mapping.
13. **`OnModelCreating` and `ApplyConfigurationsFromAssembly`.** The hook EF Core calls to build the model, and the scan that finds the configuration classes.
14. **Model, migration and snapshot.** What the database should be, how to change it, and what EF Core remembers.
15. **Migration `Up()` and `Down()`.** Apply and reverse. `migrations add` does not touch the database.
16. **`__EFMigrationsHistory`.** The table that records which migrations a database has.
17. **Cascade delete and check constraints.** A database rule for dependent rows, and a database rule for allowed values.
18. **Sequential GUIDs from EF Core.** Generated in the application, so no database default is needed.
19. **Local access versus Remote access.** The first for the hosted site, the second for tools on the laptop.
20. **Configuration priority and the `__` separator.** Higher sources override lower ones when the key matches exactly.
21. **Process-scoped environment variables.** `$env:` values live only as long as the PowerShell session.

## 12. Decisions

- Fluent API in four configuration classes is the primary way to configure the mapping.
- `ApplyConfigurationsFromAssembly()` registers the configuration classes.
- GUID primary keys are generated by EF Core, with no `NEWSEQUENTIALID()` default in the database.
- SQL defaults stay for timestamps, empty strings, `IsPinned` and `Items.Status`.
- Cascade delete stays on all three relationships.
- Check constraints (not lookup tables) stay for Category, Type and Status.
- The existing local `ProjectBrain` database is reused. No second database.
- The .NET CLI (`dotnet ef`) is used, not Package Manager Console.
- Migrations are applied to the host from the laptop with Remote access, using a temporary environment variable.

## 13. What this proves, and what it does not

- The migration applied without errors on both databases, so the model and the migration are valid for SQL Server.
- The local database shows the four tables and the history table in SSMS, and the migration script matches the design.
- `/health/db` proves the deployed API can open a connection and run `SELECT 1`. It reads no table, so it does not prove the hosted tables, defaults or indexes exist as designed. That needs the hosted SSMS checks below.
- Nothing here has tested inserts, so the defaults, check constraints, unique email rule and cascade delete have not yet been exercised.

## 14. Architecture and database state

```text
React frontend (Vercel, HTTPS)
        |
        v
ASP.NET Core Web API (MonsterASP.NET, HTTPS)
        |
        v
      EF Core (AppDbContext, Fluent API, migrations)
        |
        +--> SQL Server in Docker  (local, ProjectBrain)
        +--> SQL Server on MonsterASP.NET (hosted)
```

Both databases received the same `InitialCreate` migration. The frontend is still on localStorage and is not connected to the API.

## Open items

1. **Record the local verification results.** Save the outputs of the column, default, foreign key, index and check-constraint queries, and compare them with `schema-design.md`.
2. **Verify the hosted schema.** Open the hosted database in SSMS, confirm the four tables, run the same queries, and check `__EFMigrationsHistory`. Compare the local and hosted schemas.
3. **Run the rule checks from Step 10 of `schema-design.md`.** Duplicate email, bad status, bad type, bad category, missing project, default values, cascade delete of a project and of a user. Mark them off in that document.
4. **Update `schema-design.md`.** Remove `NEWSEQUENTIALID()` and the `DF_*_Id` defaults, add the GUID note, record the fifth index `IX_Projects_User_Created`, and note that default constraints now have generated names.
5. **Decide about default constraint names.** Step 7 required every constraint to be named. EF Core's defaults are unnamed. Either accept it or name them in a later migration.
6. **Set `UpdatedAt` in the service layer.** The SQL default only covers the insert. Item and note changes must also update the project's `UpdatedAt`, in one transaction.
7. **Add constants for Category, Type and Status.** Keep them in step with the check constraints and the React `categories.js`.
8. **Turn Remote access off again** on the host when migrations are not being run, and clear `ConnectionStrings__Default` from the PowerShell session if it is still set. Confirm User Secrets still points to the local Docker database.
9. **Check the Automated Security Protection block.** A blocked IPv4 address was shown in the panel. Confirm whether it was this machine, and keep the failed-login limit in mind when retrying connections.
10. **Collation.** Check that Docker and the hosted database use the same collation (carried forward from Task 2).
11. **Commit and merge.** Commit the Task 4 work on `feature/task-4-ef-core`, confirm no secrets or `.pubxml` files are included, and merge to `develop`.
12. **Carried forward from Task 3.** Decide what to do with the public `/health/db` endpoint, create a limited SQL login for the API (the migration ran with the database owner account), and retarget to .NET 10 before public deployment. The Task 3 item "database tables not created" is now resolved for the schema, pending item 2.

## Conclusion

Task 4 turned the hand-written design into an EF Core data layer. Four entities, four Fluent API configuration classes and `AppDbContext` now describe the schema, and one migration, `InitialCreate`, created it in both the local Docker database and the hosted MonsterASP.NET database. The first generated migration was rejected because it ignored the configuration, and the hosted run was delayed by a mismatched configuration key, and both problems were found by checking what was actually generated or read instead of assuming. What remains is to record the schema checks on both databases and to exercise the constraints with real inserts.

**Status: completed. Next: Task 5, Projects CRUD API.**
