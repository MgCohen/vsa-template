# Review

This guide gives the reviews of a PR. The flow of the review loop is in `docs/workflow.md`.

## Reviewers

Use a few specialized reviewers, not one general reviewer.

| Reviewer | Who starts it | When | Checks |
|---|---|---|---|
| Fix reviewer | Worker | Local checks, before the draft PR | Runs the architecture tests and the tests of each touched project on the fix |
| Plan reviewer | Parent | Each review loop of a draft PR | The PR against the goals of the plan and its plan step |
| Product reviewer | Parent (root) | Before the merge of a stack | The full set result, and the stack against all active plans, threads and goals |

## Finding kinds

Each finding of the plan reviewer has one kind. The kinds in the limit "Finding kinds that stop the next PR" (`docs/workflow.md`) stop the start of the next PR of the stack.

| Kind | Example |
|---|---|
| design | The step solves the problem in a different way from the plan |
| API | A public name or signature that the next step uses changes |
| data | A file format or a data shape that the next step reads changes |
| scope | The PR does work of another step, or work outside the plan |
| bug | A wrong result in one case |
| test | A behavior change with no test |
| docs | A document that does not show the current state |
| name | A name that does not follow the conventions |
