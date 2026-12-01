# ADR 0001: Layered MVVM desktop app with Avalonia

- **Status:** Accepted
- **Date:** 2026-11-04, recorded afterward from the code

## Context

ClassPulse is a single-user desktop app for teachers, and it stores its data locally. The original reasoning for the technology choice was not recorded.

## Decision

- Build the UI with Avalonia and MVVM, using CommunityToolkit.Mvvm source generators.
- Keep the layers in the order Views, ViewModels, Services, Data.
- Let view models depend on service interfaces.
- Keep domain validation in entities, with private setters.
- Map view models to views by naming convention with `ViewLocator`.

## Consequences

- View models and services can be tested without a UI, using stubs and test databases.
- Class and namespace names are part of the navigation contract.
- Reflection in `ViewLocator` is not safe for trimming.
- View models navigate through `INavigationService` and open dialogs through `IDialogService`, so they do not depend on `App` or on views. Until issue [#3](https://github.com/06luki06/ClassPulse/issues/3), they navigated through `App.Current.Services`, and one opened a window itself.
