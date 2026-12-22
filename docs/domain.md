# Domain

## Concepts

| Term | Type | Meaning |
|---|---|---|
| Class | `SchoolClass` | A group of students in one school year |
| Student | `Student` | A child in exactly one class, with optional general notes |
| Subject | `Subject` | A school subject with a name and short code, shared by all classes |
| Assessment result | `Assessment` | One student's result for an assessment in one subject |
| Subject note | `SubjectNote` | A dated note about a student in a subject |

### There is no class-assessment entity

A class assessment exists only as a set of `Assessment` rows, one per student, with the same title and subject. As a result:

- `CreateClassAssessmentAsync` creates rows only for students in the class at that time.
- A student added later has no row for earlier assessments.
- Editing one row does not affect the others.

## Grades

The scale runs from 1.0 (best) to 5.0 (worst). Higher values are worse.

The value 0.0 means the student did not participate, or that the result is not graded yet. `Assessment.IsGraded` tells the two apart. See [ADR 0004](decisions/0004-grade-scale-and-participation.md) and [ADR 0006](decisions/0006-not-graded-yet-state.md).

| Input | Stored grade | Stored `HasParticipated` | Stored `IsGraded` | Counted in statistics |
|---|---|---|---|---|
| New class assessment (`CreateUngraded`) | 0.0 | `true` | `false` | No |
| Grade 1.0 to 5.0, participated | As entered | `true` | `true` | Yes |
| Grade 0.0, any participation value | 0.0 | `false` | `true` | No |
| Grade 1.0 to 5.0, not participated | As entered | `false` | `true` | No |
| Any other grade | Rejected with `ArgumentOutOfRangeException` | | | |

The constructor and `Update` always create or leave a graded result. `UpdateFeedback` changes only the feedback and keeps a result ungraded.

### Defaults for a new assessment

`ClassDetailViewModel` creates assessments with:

- no grade: every student gets a result that is not graded yet
- the current date and time
- a weight entered as a decimal number in the current culture, such as `0,5` in German or `0.5` in English. Thousands separators are not allowed, so `0.5` in German is rejected and not read as 5. The user sees a message if the weight is invalid, and nothing is created.

These results **do not count in any average** until a teacher enters a grade or marks non-participation. The class grid shows per subject how many results are not graded yet, for example "1 not graded", and the student page and the grade editor show "Not graded yet".

Results created by versions before this rule started with the grade 1.0 and count as graded. An untouched 1.0 from such a version cannot be told apart from a real 1.0, so it is not corrected automatically.

### Grade editor

`AssessmentGradeEntryDto` keeps the two values in sync:

| Change | Effect |
|---|---|
| Participation turned off | Grade becomes 0.0 |
| Participation turned on, grade below 1.0 | Grade becomes 1.0 |
| Grade set to 0.0 or lower while participating | Participation turns off |
| Grade set above 0.0 and below 1.0 | Grade becomes 1.0, and participation turns on if it was off |
| Grade set to 1.0 or higher while not participating | Participation turns on |
| Grade or participation changed on an ungraded entry | The entry becomes graded |
| Only feedback changed on an ungraded entry | The entry stays ungraded, and saving stores only the feedback |

The input allows steps of 0.5 from 0.0 to 5.0, and other values can be typed. A value between 0.0 and 1.0, such as 0.5 from one press of the down arrow on 1.0, is not a valid grade, so it snaps up to 1.0. Snapping down to 0.0 would mark the student as absent with one key press. Non-participation is set only with the checkbox or by entering 0.0. This keeps every entry valid for `Assessment`, so saving does not fail.

## Calculations

`AssessmentService` holds both calculations. Only results with `Assessment.CountsInStatistics` count: `IsGraded`, `HasParticipated` and `Grade > 0.0`.

### Average

`CalculateSubjectAverage` returns the sum of `Grade * Weight`, divided by the sum of `Weight`, rounded to two decimal places. If no result counts, it returns 0.0.

- **Subject average:** the results in that subject.
- **Overall average:** all results across subjects, each with its own weight. It is not the average of the subject averages.
- **Display:** one decimal place in the current culture, or `-` if the average is 0.0.

### Performance drop

`HasPerformanceDrop` returns `true` when both conditions are met:

1. At least three results count.
2. The unweighted average of the two latest results, minus the unweighted average of all counted results, is at least 0.75.

The calculation ignores weights. `StudentDetailViewModel` runs it per subject.

## Validation

Shared rules are enforced through `EntityValidation`: required text uses `ArgumentException.ThrowIfNullOrWhiteSpace` (`ArgumentNullException` for `null`, `ArgumentException` for empty or whitespace), and required IDs reject `Guid.Empty` with `ArgumentException`.

| Entity | Rule | Exception |
|---|---|---|
| `SchoolClass` | Name not blank | `ArgumentNullException` on `null`, `ArgumentException` on empty or whitespace |
| `SchoolClass` | School year matches `^\d{4}/\d{4}$` | `ArgumentException` |
| `Student` | First and last name not blank | `ArgumentNullException` on `null`, `ArgumentException` on empty or whitespace |
| `Student` | Class ID not empty | `ArgumentException` |
| `Subject` | Name and code not blank | `ArgumentNullException` on `null`, `ArgumentException` on empty or whitespace |
| `SubjectNote` | Text not blank | `ArgumentNullException` on `null`, `ArgumentException` on empty or whitespace |
| `SubjectNote` | Student and subject IDs not empty | `ArgumentException` |
| `Assessment` | Title not blank | `ArgumentNullException` on `null`, `ArgumentException` on empty or whitespace |
| `Assessment` | Grade valid (see above) | `ArgumentOutOfRangeException` |
| `Assessment` | Weight finite and greater than 0 (`IsValidWeight`) | `ArgumentOutOfRangeException` |
| `Assessment` | Student and subject IDs not empty | `ArgumentException` |

Tests rely on these exception types, so changing one is a behavior change.

### Normalization

Entities trim names, notes, feedback and note text, and convert subject codes to upper case. `Assessment.Title` is not trimmed, and the school year is not trimmed.

## Deleting

- Deleting a class deletes its students and their results and notes.
- "Removing" a student from a class permanently deletes the student and their results and notes. Students cannot move between classes in the UI.
- The UI asks before both through `IDialogService.ShowConfirmationAsync`. The message names the class with its school year, or the pupil, and says that grades and notes are deleted too and that this cannot be undone. Only the button labelled with the delete text deletes. Cancelling or closing the dialog deletes nothing.
- Commit `5743d3e` had removed the confirmation for pupils on purpose. The owner decided to bring it back in issue [#19](https://github.com/06luki06/ClassPulse/issues/19), because the app has no undo.
- The app has no function to delete a subject or a single assessment.
