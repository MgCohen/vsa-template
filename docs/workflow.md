# Workflow

One task is one pull request into `main`. The worker does one local check, and CI and one review run at the same time. The test sets are in `docs/testing.md`.

## The loop

```mermaid
flowchart LR
    E[Edit] --> L[Inner loop]
    L --> P[Pull request]
    P --> C[CI: full set]
    P --> R[One review]
    C --> M[Merge]
    R --> M
```

| # | Who | Step |
|---|---|---|
| 1 | Worker | Do all edits of the task. Run no tests during the edits |
| 2 | Worker | Run the inner loop one time (`docs/testing.md`). Fix each failure, then run it again |
| 3 | Worker | Push, and open the pull request into `main` |
| 4 | Parent | Start one review agent at once. Do not wait for CI |
| 5 | Worker | Fix the CI failures and the review findings in the same pull request |
| 6 | Parent | Merge when CI is green and the review has no open finding |

The worker is the session that does the task. The parent is the session or the person that gave the task.

## Rules

- CI is the only run of the full set before the merge. Do not run the full set locally before a push. After the merge, `publish.yml` runs the full set one time on `main`.
- A second check of a commit that CI tested is not permitted. This applies to each script, each branch level and each session.
- One pull request has one review. The reviewer reads the diff against the task, and gives each finding with a file and a line.
- A review finding that is not a fault of the change goes to a GitHub issue, not into the pull request.
- Each pull request holds the `State/` files of its own build. CI fails a pull request if its build changes a `State/` file. Never edit a `State/` file by hand.
- If a `State/` file has a merge conflict, take either side. Then build again and commit the result.

Run this command one time in each clone. It turns on the merge driver of the facts files:

```bash
git config merge.facts-either.driver true
```

## Stop and ask

The worker stops and asks the parent in each of these cases:

1. The task needs a change of design, of a public API or of a file format that the task text does not give.
2. A blocker is outside the repository.
3. A change is irreversible or dangerous.
4. A test must be disabled or ignored.

## The text of a task

The parent gives the worker only these items. The worker reads all other rules in this repository.

```text
Task: <what must be true after the change>
Why: <the reason, in one or two sentences>
Not in scope: <what the worker must not change>
Rules: AGENTS.md, docs/workflow.md, docs/testing.md
Done: the pull request into main is open, and its text gives the result of the inner loop
```

## Non-goals

- No stack of pull requests. Reason: each change of a base starts a rebase and a second check of each pull request above it.
- No local gate script. Reason: a gate that repeats CI finds nothing more, and its own faults stop work.
- No list of files or lines in a task text. Reason: each error in the list becomes a question or a review finding.
