# Architecture decision records

An ADR records a significant decision and its consequences. Agents must follow accepted ADRs. To change a decision, add a new ADR that replaces the old one, and ask the user first.

| ADR | Decision | Status |
|---|---|---|
| [0001](0001-layered-mvvm-desktop-app.md) | Layered MVVM desktop app with Avalonia | Accepted |
| [0002](0002-build-enforced-rules.md) | Enforce project rules in the build | Accepted |
| [0003](0003-additive-schema-updates.md) | Additive schema updates instead of migrations | Accepted |
| [0004](0004-grade-scale-and-participation.md) | Grade scale and non-participation | Accepted |
| [0005](0005-git-hooks.md) | Check changes locally with Git hooks | Accepted |
| [0006](0006-not-graded-yet-state.md) | A "not graded yet" state for results | Accepted |
| [0007](0007-upgrade-to-dotnet-11.md) | Upgrade to .NET 11 and EF Core 11 | Accepted |
| [0008](0008-localized-initial-subject-seeding.md) | Seed default subjects in the first-start language | Accepted |

ADRs 0001, 0003 and 0004 were written afterward from the code. Their original reasoning was not recorded, so any inferred reasons are marked as such.

## Template

File name: `NNNN-short-title.md`

```markdown
# ADR NNNN: Title

- **Status:** Proposed, Accepted, or Replaced by ADR NNNN
- **Date:** YYYY-MM-DD

## Context

## Decision

## Consequences
```
