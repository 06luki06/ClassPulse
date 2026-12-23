# Architecture

ClassPulse is a single-process MVVM desktop app. It has no server, and all data is in a local SQLite file.

## Technology

| Purpose | Technology |
|---|---|
| Runtime | .NET 11, C# 15, built with the SDK from `global.json` |
| UI | Avalonia 12 with the Fluent theme, FluentIcons, compiled bindings |
| MVVM | CommunityToolkit.Mvvm source generators |
| Data | EF Core 11 with SQLite |
| Dependency injection | Microsoft.Extensions.DependencyInjection |
| Tests | NUnit 4, EF Core InMemory, in-memory SQLite |
| Installer | Inno Setup |

## Structure

| Path | Responsibility |
|---|---|
| `ClassPulse/Program.cs` | Process entry point and Avalonia configuration |
| `ClassPulse/App.axaml(.cs)` | Startup, global exception handlers, styles |
| `ClassPulse/AppServices.cs` | Dependency injection registrations and scope validation |
| `ClassPulse/ViewLocator.cs` | Maps view models to views by naming convention |
| `ClassPulse/Utils.cs` | Locates the application data folder |
| `ClassPulse/Data/` | `AppDbContext`, `AppSettings`, `DatabaseSchemaUpdater` |
| `ClassPulse/Data/Entities/` | Domain entities and their validation |
| `ClassPulse/Services/` | Data access, calculations, settings and dialogs |
| `ClassPulse/ViewModels/` | Page state and commands |
| `ClassPulse/ViewModels/Dialogs/` | Dialog state, including `InputField` |
| `ClassPulse/Views/` | AXAML pages and dialog windows |
| `ClassPulse/Resources/` | Localized text |
| `ClassPulse/Styles/AppTheme.axaml` | Colors and brushes for light and dark themes |
| `Tests/` | Automated tests, mirroring the `ClassPulse/` folders |
| `build.ps1`, `ClassPulseSetup.iss` | Publishing and installer |
| `.pre-commit-config.yaml`, `scripts/hooks/` | Git hooks. See [ADR 0005](decisions/0005-git-hooks.md) |
| `.github/` | CI, CodeQL and Dependabot |

## Layers

```text
Views (AXAML)
   | compiled bindings
ViewModels
   | service interfaces
Services
   | AppDbContext
Data and Entities
   |
SQLite: %LOCALAPPDATA%\ClassPulse\classpulse.db
```

## Startup

`App.OnFrameworkInitializationCompleted` performs these steps in order:

1. Registers the handlers for unhandled exceptions.
2. Builds the service provider with `AppServices.Build`.
3. Loads the settings and applies the theme and culture.
4. Calls `DatabaseSchemaUpdater.EnsureCreatedAndUpToDate` with a context from the factory, and disposes it afterward.
5. Resolves `MainWindowViewModel` and opens `MainWindow`.
6. When the window has opened, calls `MainWindowViewModel.InitializeAsync`, which loads the start page. `OnFrameworkInitializationCompleted` is synchronous, so it cannot await the load itself.

## Dependency injection

Registrations are in `AppServices.Build`.

| Service | Registered lifetime |
|---|---|
| `IDbContextFactory<AppDbContext>` | Singleton |
| `TimeProvider` / `TimeProvider.System` | Singleton |
| `IClassService` / `ClassService` | Singleton |
| `IAssessmentService` / `AssessmentService` | Singleton |
| `IDialogService` / `AvaloniaDialogService` | Singleton |
| `ISettingsService` / `SettingsService` | Singleton |
| `IThemeService` / `AvaloniaThemeService` | Singleton |
| `IUpdateCheckService` / `UpdateCheckService` | Singleton |
| `INavigationService` / `NavigationService` | Singleton |
| `HomeViewModel`, `SettingsViewModel` | Transient |
| `MainWindowViewModel` | Singleton |

All view models are resolved from the root provider, so nothing is registered as scoped. Services hold no state: each operation creates its own `AppDbContext` from the factory and disposes it when it finishes. See [Concurrency and tracking](data.md#concurrency-and-tracking).

The provider is built with `ValidateScopes` and `ValidateOnBuild`. A registration that makes a singleton depend on a scoped service fails when the app starts, and `AppServicesTests` checks this. Do not register `AppDbContext` or a service that holds one as scoped and resolve it from a view model.

`ClassDetailViewModel` and `StudentDetailViewModel` are not registered. They need runtime arguments, so the calling view model creates them and passes its services on.

## Navigation

`MainWindow` contains a `ContentControl` bound to `MainWindowViewModel.CurrentView`. Setting that property changes the page, and `ViewLocator` creates the matching view.

| View model | View |
|---|---|
| `HomeViewModel` | `HomeView` |
| `ClassDetailViewModel` | `ClassDetailView` |
| `StudentDetailViewModel` | `StudentDetailView` |
| `SettingsViewModel` | `SettingsView` |

`ViewLocator` replaces `ViewModel` with `View` in the full type name. A page therefore works only if the namespace and class name follow this pattern. It handles only types that derive from `ViewModelBase`.

View models navigate only through the injected `INavigationService`, never through `App.Current`. `NavigationService` forwards each call to `MainWindowViewModel`. It receives a factory instead of the view model itself and calls it on each navigation, because `MainWindowViewModel` depends on `HomeViewModel`, which depends on `INavigationService`.

A page that opens another page creates its view model and passes its services on, including `INavigationService`. `MainWindowViewModel` does the same for `SettingsViewModel`.

`INavigationService` takes view model types, so `Services/` depends on `ViewModels/` here, as `IDialogService` already does for the dialog view models.

### Loading pages

Page view models load nothing in their constructors. Pages with data implement `ILoadablePage`, and `MainWindowViewModel` calls `LoadAsync` after it shows the page:

| Navigation | Loads |
|---|---|
| `InitializeAsync`, once at startup | The start page |
| `NavigateToHome` | Nothing. The start page keeps its data and selected class |
| `NavigateToClassDetailAsync` | The class page, also when returning from a student page |
| `NavigateToStudentDetailAsync` | The student page |
| `NavigateToSettings` | Nothing. The settings page has no data to load |

Loads run through `ViewModelBase.RunSequentiallyAsync`. A load that starts while another load of the same page is running waits for it, so loads never interleave and add rows twice. A page also reloads itself this way after a command changes its data.

## Dialogs

| Dialog | View model | Opened by |
|---|---|---|
| `InputDialogWindow` | `InputDialogViewModel` | `IDialogService.ShowInputDialogAsync`, and `IDialogService.ShowConfirmationAsync` without fields |
| `MessageDialogWindow` | `MessageDialogViewModel` | `IDialogService.ShowMessageAsync`, for example to report invalid input, load errors and unhandled exceptions |
| `AssessmentGradeEditWindow` | `AssessmentGradeEditViewModel` | `IDialogService.ShowAssessmentGradeEditorAsync` |

All dialogs are opened by `AvaloniaDialogService`. View models never create windows. For the grade editor, the view model creates `AssessmentGradeEditViewModel` and passes it in, and the method returns whether the user saved.

A dialog's view model raises `OnCloseRequested`, and `AvaloniaDialogService` subscribes to close the window. Without that subscription, the dialog's buttons do not close it.

`InputField` supports three kinds of input: a dropdown when it has options, a multi-line box when `isMultiline` is set, and a single-line box otherwise. `InputDialogViewModel.GetValue` finds a field by its label, so labels must be unique within a dialog.

## Settings, theme and language

- `SettingsService` stores `AppSettings` in `%LOCALAPPDATA%\ClassPulse\settings.json`. If reading or parsing fails, it falls back to defaults, backs up a corrupt JSON file to `settings.json.corrupt`, and keeps the error so `MainWindowViewModel.InitializeAsync` reports it once the window is open.
- `SettingsViewModel` applies themes through `IThemeService`, saves changes (including `CheckForUpdatesOnStartup`) through `ISettingsService`, displays the current app version from `IUpdateCheckService`, and shows an error dialog if saving fails.
- When `CheckForUpdatesOnStartup` is enabled (the default), `MainWindowViewModel.InitializeAsync` queries GitHub Releases via `IUpdateCheckService` after loading the start page and displays a dismissible update banner in `MainWindow` if a newer version is available. Clicking **Install update** downloads the installer asset from GitHub Releases into a temporary folder, verifies its SHA-256 checksum when a `.sha256` asset is published, launches the installer, and raises `ShutdownRequested` so `App` closes cleanly (with a fallback button to open the GitHub Release page on failure). Development builds (`0.0.0`) and offline/error cases fail silently without showing a notification.
- Supported languages are `de` and `en`. On first start without `settings.json`, the default language is `de` when the system UI language is German and `en` otherwise. The neutral resources are English.
- AXAML reads text through `x:Static`, which is evaluated when a view is created. Text changes after a language switch only in views created afterward.

## Error handling

`App` handles three kinds of unhandled exceptions: UI thread, unobserved task and app domain. It shows the exception message with `IDialogService.ShowMessageAsync`, so the dialog's button closes it like any other message. Before the service provider is built, or without a main window, nothing is shown. Handled UI thread exceptions do not end the app.

`MainWindowViewModel` handles errors of page loads with `IDialogService.ShowMessageAsync` and the `Dialog_LoadFailed_*` texts, and the app keeps running with the page shown. Mutation commands in `HomeViewModel`, `ClassDetailViewModel`, `StudentDetailViewModel`, and `AssessmentGradeEditViewModel` also catch errors and report them through `IDialogService`.

No view model starts a task without awaiting it. Do not add `_ = SomethingAsync()` to a constructor.
