# ADR 0008: Seed default subjects in the first-start language

- **Status:** Accepted
- **Date:** 2026-12-22

## Context

`AppDbContext.OnModelCreating` previously seeded the three default subjects (`Mathematik` / `M`, `Deutsch` / `D`, `Sachunterricht` / `SU`) in German only via `HasData`, and `AppSettings.Language` always defaulted to `de`. As a result, English users always started with German subject names.

Two main alternatives were considered:

1. Translate seeded subjects at display time by matching their fixed IDs. This would follow later language switches and cover existing databases, but adds display-time special cases and interacts with future subject renaming.
2. Detect the system UI language on first start and seed the default subjects once in that language when creating a new database, treating subjects afterward as ordinary user-editable data.

## Decision

Adopt option 2:

- When no `settings.json` exists, `AppSettings.Language` defaults to `de` if `CultureInfo.CurrentUICulture` is German, and `en` otherwise.
- Remove `HasData` for `Subject` from `AppDbContext.OnModelCreating`.
- When `DatabaseSchemaUpdater.EnsureCreatedAndUpToDate` creates a new database (`EnsureCreated()` returns `true`), seed the three default subjects with their existing fixed IDs using the localized `Seed_Subject_*` resource strings:
  - German (`de`): `Mathematik` (`M`), `Deutsch` (`D`), `Sachunterricht` (`SU`)
  - English (`en`): `Mathematics` (`M`), `German` (`G`), `General Studies` (`GS`)
- Existing databases are not modified.

## Consequences

- New installations on English (or other non-German) Windows systems start in English with English default subjects.
- Existing databases keep their stored subject names unchanged, regardless of language switches.
- Switching languages later does not rename already stored subjects, keeping subjects simple, user-owned records that can be renamed freely in the future without special-case flags.
