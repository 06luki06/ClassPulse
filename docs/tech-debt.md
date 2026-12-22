# Technical debt

These are known problems in the existing code. Never copy these patterns into new code. Fix an item only if your task asks for it, and then remove its entry.

All items come from reading the code on 2026-11-04. They have not been reproduced in the running app.

Each item links to the GitHub issue that describes what to do.

## Possible defects

All items in this section have been resolved.

## Architecture

All items in this section have been resolved.

## Model consistency

All items in this section have been resolved.

## Unused code

Nothing in the app calls these members. Check with the user before removing them, because they may be for planned features. See issue [#31](https://github.com/06luki06/ClassPulse/issues/31).

- `IClassService.SearchStudentAsync`
- `IAssessmentService.GetAssessmentsByTitleAndSubjectAsync`
- `IAssessmentService.AddSubjectNoteAsync`, which means the UI cannot create subject notes
- `Student.UpdateDetails`, `SubjectNote.UpdateText`

## Build and platform

All items in this section have been resolved.
