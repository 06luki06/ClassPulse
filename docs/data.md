# Data

## Storage

| File | Contents | Path |
|---|---|---|
| `classpulse.db` | SQLite database | `%LOCALAPPDATA%\ClassPulse\` |
| `settings.json` | Theme and language | `%LOCALAPPDATA%\ClassPulse\` |

These paths are fixed in code, and they hold real personal data. See [Data protection](../AGENTS.md#data-protection).

## Model

```text
SchoolClass 1 --- n Student        cascade delete
Student     1 --- n Assessment     cascade delete
Student     1 --- n SubjectNote    cascade delete
Subject     1 --- n Assessment     restrict delete
Subject     1 --- n SubjectNote    restrict delete
```

All primary keys are GUIDs created in the entity constructor.

## Entity pattern

- Properties have private setters.
- Each entity has a private parameterless constructor for EF Core.
- Public constructors and methods validate their input.
- Collections are private `List<T>` fields, exposed as `IReadOnlyCollection<T>`.
- `Student.FirstName`, `Student.LastName` and `SubjectNote.Text` are non-nullable in C#, but mapped with `IsRequired(false)` in `AppDbContext` so the SQLite schema stays identical to existing databases.

## Automatic loading

`AppDbContext` configures these navigations with `AutoInclude`, so they load with every query:

- `Assessment`: `Subject`
- `SubjectNote`: `Subject`

`SchoolClass.Students` and `Student` navigations (`SchoolClass`, `Assessments`, `SubjectNotes`) do not load automatically. Services include only what each query needs, using `.AsSplitQuery()` where multiple collections are loaded and `.AsNoTracking()` for read-only queries.

## Seed data

When `DatabaseSchemaUpdater.EnsureCreatedAndUpToDate` creates a new database, it seeds three subjects with fixed IDs in the active language (see [ADR 0008](decisions/0008-localized-initial-subject-seeding.md)):

- German (`de`): Mathematik (`M`), Deutsch (`D`), Sachunterricht (`SU`)
- English (`en`): Mathematics (`M`), German (`G`), General Studies (`GS`)

Seed data is written only when `EnsureCreated` creates a new database. **Existing databases are not modified, and later language changes do not rename stored subjects.**

## Schema updates

The app does not use EF Core migrations. See [ADR 0003](decisions/0003-additive-schema-updates.md).

At each start, `DatabaseSchemaUpdater.EnsureCreatedAndUpToDate` does the following:

1. Calls `EnsureCreated`, which only creates a database that does not exist yet. If it created the database, seeds the three default subjects in the active language.
2. Compares every mapped column with `PRAGMA table_info`, and runs `ALTER TABLE ... ADD COLUMN` for each missing one.

### What reaches existing databases

| Model change | Reaches existing databases |
|---|---|
| New scalar property or column | Yes |
| New table or entity | **No** |
| Renamed or removed column | **No** |
| Changed type, nullability or default of an existing column | **No** |
| New index, key or foreign key constraint | **No** |
| New or changed seed data | **No** |

A change marked "No" must not be made without a migration plan agreed with the user. Otherwise, teachers' installed copies may fail or lose data on update.

### Defaults for new columns

The default of a new column, in order of priority:

1. The configured `HasDefaultValueSql`
2. The configured `HasDefaultValue`
3. For non-nullable columns, the CLR default (`0`, `false`, or an empty string)

Existing rows receive this value.

### `HasParticipated`

`Assessment.HasParticipated` has the database default `true`, because all older results count as participated. It is also configured with `ValueGeneratedNever`. Without this, EF Core would treat `false` as "not set" and store the database default `true`. Use this pair for any new `bool` column whose default is `true`.

### `IsGraded`

`Assessment.IsGraded` uses the same pair: the database default `true` and `ValueGeneratedNever`. Results that existed before the column count as graded, and EF Core stores `false` for new results that are not graded yet. See [ADR 0006](decisions/0006-not-graded-yet-state.md).

## Concurrency and tracking

Each service operation creates its own `AppDbContext` from `IDbContextFactory<AppDbContext>` and disposes it before it returns.

- **Returned entities are detached.** Changing one does not change the database. To save a change, call a service method, which loads the entity again by its ID.
- **Every read returns current data**, including changes from other operations.
- **Overlapping operations are safe**, because they do not share a context. SQLite still serializes writes.
- **Navigations are loaded only at query time.** `AutoInclude` navigations and explicit `Include` calls are available after the context is disposed. Any other navigation stays `null` or empty, because lazy loading is not enabled. Within one query, EF Core also sets inverse navigations, such as `Assessment.Student` for a loaded student's results.
- **Deletes load what they cascade to.** `DeleteClassAsync` and `RemoveStudentFromClassAsync` explicitly include dependent students, assessments and notes, so EF Core deletes them even on providers without database cascade. The database's `ON DELETE CASCADE` also covers these relationships, including in databases created by older versions.

In tests, `TestDbContextFactory` in `Tests/Stubs/` creates contexts in the same way. Check results with a new context, because a context that arranged the data still holds the old values.
