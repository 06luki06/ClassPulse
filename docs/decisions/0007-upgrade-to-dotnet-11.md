# ADR 0007: Upgrade to .NET 11 and EF Core 11

- **Status:** Accepted
- **Date:** 2026-12-20

## Context

The repository targeted `.NET 10` (`net10.0`) with SDK `10.0.403` pinned in `global.json` and EF Core 10 packages. `.NET 11` (`11.0.101`) is now released and installed on the development machine, and Dependabot has started proposing `.NET 11` package updates (#60, #61).

## Decision

Upgrade the solution, installer, CI workflow and Microsoft/EF Core packages to `.NET 11`:

- Pin `.NET SDK` `11.0.101` (`latestPatch`) in `global.json`.
- Target `net11.0` in `ClassPulse/ClassPulse.csproj` and `Tests/Tests.csproj`, and update `ClassPulseSetup.iss` accordingly.
- Update `.github/workflows/ci.yml` to install `.NET 11` (`11.0.x`).
- Upgrade `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.EntityFrameworkCore.InMemory` and `Microsoft.Extensions.DependencyInjection` to `11.0.1`.
- Fix the new analyzer findings introduced by the `.NET 11` SDK under `AnalysisLevel=latest-recommended` (`CA1860`).

## Consequences

- Contributors and CI must use `.NET SDK 11.0.101` (or a newer patch in the `11.0.x` line).
- `DatabaseSchemaUpdaterOldFormatTests` continues to verify that existing SQLite databases created with older versions still open and update under EF Core 11.
- Dependabot PRs #60 and #61 are superseded by this upgrade.
