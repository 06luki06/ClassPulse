# Testing

Run the tests with:

```powershell
dotnet test ClassPulse.slnx -c Release
```

## Structure

`Tests/` mirrors `ClassPulse/`:

| Path | Tests | Dependencies |
|---|---|---|
| `Tests/Data/Entities/` | Validation and behavior of entities | None |
| `Tests/Data/DatabaseSchemaUpdaterTests.cs` | Schema updates and database defaults | In-memory SQLite |
| `Tests/Data/DatabaseSchemaUpdaterOldFormatTests.cs` | A database in the format of the oldest installed copies still opens and updates. Its schema and values are copied from a database created with EF Core 8, so do not regenerate them | SQLite in a temporary file |
| `Tests/Services/` | Services. `ServiceContextLifetimeTests` checks the short-lived contexts: overlapping calls, fresh reads, detached entities and cascading deletes | EF Core InMemory, SQLite in a temporary file, temporary files for settings |
| `Tests/AppServicesTests.cs` | The service provider builds with scope validation, and services get a new context for each operation | None. The database file is never opened |
| `Tests/ViewModels/` | View model logic | Stubs from `Tests/Stubs/` |
| `Tests/ResourcesTests.cs` | Matching keys and non-blank values in both languages | Compiled resources |
| `Tests/ThemeAndConventionsTests.cs` | Theme dictionary key parity, WCAG AA contrast of interactive foregrounds, absence of hardcoded colors/strings in views, and `Async` suffix on ViewModel async methods | Files in the repository root, compiled view models |
| `Tests/ReleaseScriptsTests.cs` | `build.ps1`, `ClassPulseSetup.iss`, `ClassPulse.csproj`, and `.github/workflows/release.yml` support tag-based versioning with a `0.0.0` dev fallback, add the short commit hash, run checks, and package the output folder of the target framework. Reads the file text and runs neither script | Files in the repository root |
| `Tests/HookScriptsTests.cs` | The scripts in `scripts/hooks/` block data files and invalid commit messages, and the hook and CI configuration use them correctly | Runs the scripts with `powershell`, temporary files |
| `Tests/UtilsTests.cs` | Helper methods | File system. Creates `%LOCALAPPDATA%\ClassPulse\` if it is missing, and reads no files in it |

The project has no UI tests. Do not rely on tests to check AXAML layout or bindings.

## Rules

- Use NUnit with `Assert.That`.
- Name tests `Method_Condition_ExpectedResult`.
- Each test must set up its own state, with a unique database name and temporary file paths.
- Tests must not access `classpulse.db` or `settings.json` in `%LOCALAPPDATA%\ClassPulse\`. `UtilsTests` is the only test allowed to use that folder.
- Use invented names such as "Max Mustermann".
- Do not weaken or delete a test to get a build passing. If a behavior changes on purpose, change the test in the same commit and say why.

## Choosing a test database

| Purpose | Use |
|---|---|
| Service logic and queries | EF Core InMemory, `UseInMemoryDatabase(Guid.NewGuid().ToString())` |
| SQL, defaults, schema and constraints | SQLite with `Data Source=:memory:` and an open connection |

EF Core InMemory does not behave like SQLite. It ignores relational constraints and does not run SQL, so any test of database behavior must use SQLite.

## Stubs

`Tests/Stubs/` has `ClassServiceStub`, `AssessmentServiceStub`, `DialogServiceStub`, `NavigationServiceStub`, `ThemeServiceStub`, `UpdateCheckServiceStub`, and `TestDbContextFactory`. When an interface changes, update its stub too.

- `TestDbContextFactory` creates a new `AppDbContext` on each call, as the app's factory does. Pass it to `ClassService` and `AssessmentService`. After a service call, check the database with a new context from the same factory.

- `NavigationServiceStub` records each navigation. Assert on it to test that a command changes the page.
- `DialogServiceStub` returns the configured results and records the input dialogs, messages, confirmations and grade editors it was asked to show. `NextConfirmationResult` is `false` by default, so a test that deletes must confirm first.
- `ClassServiceStub` can make page loads fail with `ReadException`. With `HoldReads` and `ReleaseHeldReads`, it holds reads and then releases them one at a time on the test thread, so a test can make two loads overlap without depending on thread timing.
- Page view models do not load in their constructors. Call `LoadAsync` (through `ILoadablePage`) or the page's load method before asserting on loaded data. Never wait with `Task.Delay`.

## Test patterns

Testing that invalid input is rejected:

```csharp
[Test]
public void Constructor_WithNullName_ThrowsArgumentNullException()
{
    Assert.Throws<ArgumentNullException>(() => _ = new Subject(null!, "M"));
}

[TestCase("")]
[TestCase("   ")]
public void Constructor_WithBlankName_ThrowsArgumentException(string invalidName)
{
    Assert.Throws<ArgumentException>(() => _ = new Subject(invalidName, "M"));
}
```

Use `!` when a test passes `null` on purpose, and `_ =` when it creates an object only to trigger an exception.

## Limitations

- `App`, `Program`, `ViewLocator` and the views have `[ExcludeFromCodeCoverage]`.

## Coverage

`coverlet.collector` is installed. There is no required coverage threshold. CI shows the line coverage in the job summary.

```powershell
dotnet test ClassPulse.slnx --collect:"XPlat Code Coverage"
```
