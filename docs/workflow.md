# Workflow

One task is one pull request into the trunk. The trunk is the branch `integration/stop-1`: it holds the work that is not in `main`. The worker runs one local gate, and CI and one review run at the same time. The purpose of each gate is in `docs/testing.md`.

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
| 2 | Worker | Run the local gate of the moment (see "Moments"). Correct each failure, then run it again |
| 3 | Worker | Push, and open the pull request into the trunk |
| 4 | Parent | Start one review agent at once. Do not wait for CI |
| 5 | Worker | Fix the CI failures and the review findings in the same pull request |
| 6 | Parent | Merge when CI is green and the review has no open finding |

The worker is the session that does the task. The parent is the session or the person that gave the task.

## Moments

| Moment | Gate |
|---|---|
| During the edits | None |
| Before each push | Inner loop |
| Before a push that changes a build input or a build test | Full set, locally, one time for each such push |
| After the push | CI and the review |
| After a CI failure | None: run the failed class locally |

A build input is a file whose faults only the build tests can find. A build test is a class with the category `Package` or `Build`: the inner loop does not run it. The first command prints the build inputs of a change, and the second command prints its build tests:

```bash
git diff --name-only origin/integration/stop-1...HEAD | grep -E '\.(props|targets)$|\.editorconfig$|global\.json$|^src/packages/|^src/tooling/Templates/|^tests/(Shared|Fixtures/Built|Fixtures/Notes)/|^scripts/archive/|^solution\.cs$|\.csproj$'
git diff --name-only origin/integration/stop-1...HEAD -- tests | xargs grep -lE 'Category\("(Package|Build)"\)' 2>/dev/null
```

A deleted build test file does not show in the second command. A change that deletes one also gets the full set.

## Rules

- Send the corrections of CI and of the review in one push. Each push starts CI again.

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
5. A gate does not pass after 3 correction rounds.

## The text of a task

The parent gives the worker only these items. The worker reads all other rules in this repository.

```text
Task: <what must be true after the change>
Why: <the reason, in one or two sentences>
Not in scope: <what the worker must not change>
Rules: AGENTS.md, docs/workflow.md, docs/testing.md
Done: the pull request into the trunk is open, and its text gives the result of the local gate
```

## Non-goals

- No stack of pull requests. Reason: each change of a base starts a rebase and a second check of each pull request above it.
- No local gate script. Reason: a script that is not a gate of `docs/testing.md` adds its own faults, and they stop work.
- No list of files or lines in a task text. Reason: each error in the list becomes a question or a review finding.
