# ADR 0006: A "not graded yet" state for results

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

A new class assessment created one result per student with the grade 1.0, the best grade, and participation on. These results counted in all averages until a teacher edited every one, so averages looked better than they were (TD-05, issue [#16](https://github.com/06luki06/ClassPulse/issues/16)).

Starting with the grade 0.0 instead would need no schema change. Under [ADR 0004](0004-grade-scale-and-participation.md), however, 0.0 means "did not participate", so "not graded yet" and "absent" would look the same. The owner chose a separate state.

## Decision

- `Assessment.IsGraded` records whether a teacher has entered a grade or marked non-participation.
- A new class assessment creates its results with `Assessment.CreateUngraded`: grade 0.0, `HasParticipated` `true`, `IsGraded` `false`.
- `Assessment.Update` always sets `IsGraded` to `true`. `Assessment.UpdateFeedback` changes only the feedback, so feedback can be saved without grading.
- `Assessment.CountsInStatistics` is the one rule for statistics: `IsGraded && HasParticipated && Grade > 0.0`. Averages and the performance drop use it.
- The column has the database default `true`, with `ValueGeneratedNever`, like `HasParticipated`.

## Consequences

- Results that existed before this column count as graded. An untouched 1.0 from an older version cannot be told apart from a real 1.0, so it cannot be corrected automatically.
- The value 0.0 has two meanings, told apart by `IsGraded`: not graded yet (`false`), or did not participate (`true`, with `HasParticipated` `false`). Code that reads `Grade` must check `IsGraded` or use `CountsInStatistics`.
- The grade editor marks an entry as graded only when its grade or participation changes. Saving an untouched entry keeps it ungraded and saves only its feedback.
- The class grid shows how many results per subject are not graded yet, and the student page and the grade editor show "Not graded yet" for such a result.
- This amends ADR 0004: statistics now also require `IsGraded`.
