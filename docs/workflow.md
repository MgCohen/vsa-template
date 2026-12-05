# Workflow

This guide gives the rules for a session that builds a plan in this repository: the size of a PR, the stack of PRs, the review loop, the State/ files, the merge, and when to stop and ask. The test rules are in `docs/testing.md`. The review rules are in `docs/review.md`.

These rules are the local version for now. Issue #507 moves them into the orchestrator flow.

## Terms

| Term | Meaning |
|---|---|
| Worker | The session that does the work of a plan step: a child, a child of a child, or a subagent |
| Parent | The session that started the worker: the orchestrator or a supervisor session |
| Agent | A subagent that the parent or the worker starts for a check |
| Stack | The PRs of one plan, each PR on top of the PR before it |

## Limits

Change a limit here only. All rules below read their values from this table.

| Limit | Value |
|---|---|
| Lines changed in one PR (documents do not count) | 500 |
| Code files changed in one PR (meta files and folders do not count) | 15 |
| Work time on one PR | 30 min |
| Rounds of the local fix loop | 3 |
| Finding kinds that stop the next PR | design, API, data, scope |

## Size of a PR

- One PR holds one plan step.
- A PR stays inside the limits of lines, code files and work time.
- The limits apply to each worker, also to a subagent.

## Flow of one PR

| # | Who | Step |
|---|---|---|
| 1 | Worker | Do all edits of the plan step. Run no tests during the edits |
| 2 | Worker | Run the local checks (`docs/testing.md`) and fix the findings. Repeat until no local finding remains |
| 3 | Worker | Open a draft PR on top of the stack, and notify the parent |
| 4 | Parent | Start an agent for the detailed review (`docs/review.md`) |
| 5 | Parent | Send the findings to the worker. The worker fixes them. Steps 4 and 5 repeat |
| 6 | Parent | After each review loop, decide if the next PR of the stack starts |

### Start of the next PR

The next PR can start before all findings of the PR below are fixed.

1. Default: the next PR starts when no open finding has a kind in the limit "Finding kinds that stop the next PR". The rubric can also hold a number, for example a maximum count of open findings.
2. The parent can decide differently from the rubric. Then it gives the worker the reason in one line.
3. If the PR below must change completely, cancel the PRs above it and start them again.

## Stack and merge

- Stack all PRs of one plan.
- Merge the stack only when all its PRs are done.
- Exception: if a PR of one stack unlocks the work of a parallel session, merge the stack up to that PR.
- Never merge into main and then fix main.

Before the merge of a stack:

1. Merge main HEAD into the top PR of the stack.
2. Fix all conflicts and failures on the stack.
3. Run the full set on the top PR.
4. Write the SHA of main in the PR text.
5. The parent merges only if that SHA is still main HEAD. If main moved, do steps 1 to 4 again.

## State/ files

- The State/ files of a PR come from `dotnet build Umpire.slnx` on the top PR. A test run before or after the build does not change them.
- Never edit a State/ file by hand.
- If a State/ file has a merge conflict, take either side. Then build again and commit the result.

## Stop and ask

The worker stops and asks the parent in each of these cases:

1. The local fix loop passes its limit of rounds.
2. The work on one PR passes the work time limit.
3. A blocker is outside the scope of the work, for example a change in another repository.
4. A change outside the brief or the plan is irreversible or dangerous.
5. A change passes the limits of one PR.
6. A test must be disabled or ignored.

The parent answers the question itself, or sends it to the user. It examines these cases in this order:

| # | Case | The parent |
|---|---|---|
| 1 | A user instruction overrides the workflow, for example "answer for me while I am away" | Does what the instruction says |
| 2 | A technical question, or a question that other sessions defined or answered | Answers |
| 3 | A blocker in the scope of the parent, and it is safe, wanted or planned | Answers |
| 4 | A PR past the limits | Examines how much and why, then answers |
| 5 | A test to disable or ignore, and the overall work or a test instruction covers it | Answers |
| 6 | All other questions | Sends the question to the user |
