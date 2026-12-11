# Workflow

One task is one pull request into the trunk. The trunk is the branch `integration/stop-1`: it holds the work that is not in `main`. The worker runs the full set locally, and one review reads the change. Nobody waits for CI: it runs on the trunk after the merge. The purpose of each gate is in `docs/testing.md`.

## The loop

```mermaid
flowchart LR
    E[Edit] --> L[Full set, local]
    L --> P[Pull request]
    P --> R[One review]
    R --> M[Merge]
    M --> C[CI on the trunk]
```

| # | Who | Step |
|---|---|---|
| 1 | Worker | Do all edits of the task. The inner loop is permitted during the edits, and it is not necessary |
| 2 | Worker | Run the full set (`docs/testing.md`) in rounds, as "Rounds" says |
| 3 | Worker | Push, and open the pull request into the trunk |
| 4 | Parent | Start one review agent at once |
| 5 | Worker | Correct the findings that you accept in one round, in the same pull request. Give the parent one line for each finding that you do not accept |
| 6 | Parent | Merge when the pull request text gives a green full set for its head commit, the review has no open finding, and the last complete CI run of the trunk is not red |
| 7 | Parent | Read the CI run of the trunk after the merge. If it is red, see "Rules" |

The worker is the session that does the task. The parent is the session or the person that gave the task.

## Rounds

A round is one piece of work with a scope that is agreed before it starts. The worker does all changes of the scope, then runs one full set, then collects all results.

| Scope of a round | Example |
|---|---|
| A task, or a step of a plan | Step A2a of the plan |
| The changes that a review asks for | The 6 findings of one review |
| The failures of a run | The 4 failed tests of the round before |
| The findings of a rule pass | The findings of one code rule in all files |

The full set gives failures. The review gives findings.

| # | Step |
|---|---|
| 1 | Do all changes of the scope |
| 2 | Run the full set one time. Let it run to its end |
| 3 | Collect each failure of the run |
| 4 | If the run is green, stop. If not, correct all failures, and start the next round |

- Do not run the full set after each edit, each commit or each push. A commit and a push are free.
- Run one test project alone only to find a failure during the edits. Do not run it directly before the full set: the full set holds the same tests and gives all failures in about 2 minutes.
- Commit each group of changes that have one purpose (an area, a step of the task, or findings with one cause). Do not make one commit for each file or one commit for the full round, unless the round is small.
- Do not run the full set if no file other than a document changed after the last run.
- The build of the run can write `State/` files. Commit them with the round. That commit needs no new run: the run that wrote the files tested them.
- A failure counts as passed only in the cases of "Cause of a failed run" in `docs/testing.md`.
- If 3 runs in a row are red, stop and ask.

## Rules

- The full set runs on this machine in about 2 minutes, and CI needs about 9 minutes for the same tests. So the local full set is the gate for a pull request. CI is the net: it runs on each push to the trunk, it adds Linux and .NET 8, and it is the gate for the next merge and for `main`. A pull request has no CI run.
- A red CI run of the trunk stops other merges. Run its failed job again one time (`gh run rerun <run> --failed`). If it stays red, correct it first.
- The inner loop (`docs/testing.md`) is not a gate. Use it for a fast answer during the work.
- A second local full set of a commit that passed is not permitted. This applies to each script, each branch level and each session.
- One pull request has one review. The reviewer reads the diff against the task, and gives each finding with a file and a line.
- After a round that corrects findings of code, the parent gives the diff of the correction to the same review agent. The agent answers two questions: is each finding closed, and do the changed lines have a new fault. A correction of only documents gets no second read.
- The review examines code and behavior. It does not report a finding that changes no code result: the wording of a document, of a name or of the pull request text. A finding in a test is a finding of code. The review reports one type of text fault: a behavior change that the pull request text does not name.
- At the end of a group of tasks, the parent gives one task for the documents: correct each document that names an item that the group removed or renamed, or that gives a behavior that a pull request of the group changed. It needs no run.
- A review finding that is not a fault of the change goes to a GitHub issue, not into the pull request.
- Each pull request holds the `State/` files of its own build: after the build of the full set (`-p:UmpireRunEngine=true`), `git status` shows no change in a `State/` folder. A build with no `-p:UmpireRunEngine=true` runs no engine, so it does not write `State/Definitions/`. CI fails a commit if its build changes a `State/` file. Never edit a `State/` file by hand.
- If a `State/` file has a merge conflict, take either side. Then build again and commit the result.

Run this command one time in each clone. It turns on the merge driver of the facts files:

```bash
git config merge.facts-either.driver true
```
## Tasks beside each other

Two tasks that start from the trunk can change the same file. The pull request that merges second has the conflict.

- When the trunk moves and a pull request no longer merges, its worker merges the trunk into the branch, with no rebase. That merge is the scope of one round: correct the conflict, run the full set one time, push.
- If the review of that pull request is not complete, do not merge the trunk yet. Wait for the findings, then do the merge and the corrections in one round, with one full set.
- The worker corrects only its own side of a conflict. If the two changes cannot both be true, stop and ask.

## Tasks in a chain

A task that needs unmerged work starts from the branch of that pull request. Each other task starts from the trunk. Use a chain only when the task cannot start from the trunk.

| Case | Rule |
|---|---|
| The base of the upper pull request | The trunk, as for each pull request |
| The review of the upper pull request | The parent gives the reviewer the diff against the branch below |
| The branch below changes | Merge it into the upper branch, with no rebase. The next round of the upper branch tests the merge. If the merge brings code and the upper branch has no round to do, run the full set on the upper branch in the same turn |
| Findings for a lower branch arrive during a round | Complete the round. Then correct all open findings of the lower branches, run each corrected branch one time, and merge up the chain one time |
| Findings for the upper branch are open when the lower branch merges into it | Merge, correct the findings of the upper branch, and then run the full set one time for both |
| The merge | From the bottom. The upper branch contains the merged head of the pull request below |
| The pull request below is closed with no merge | The upper worker stops and asks |
| A task that needs two open pull requests that are not one chain | Not permitted. Stop and ask |

## The state line

The last line of each turn of a session in a task is one state line. It says why the turn ended. A person does not write it.

```text
STATE: done
STATE: question for user
STATE: question for <session>
STATE: wait for <session>
```

| Line | Meaning |
|---|---|
| `done` | This session has no open action, and it waits for nothing |
| `question for user` | Only the user can answer. A worker uses it when its parent is a person |
| `question for <session>` | A named session must answer. A "Stop and ask" case goes to the parent session |
| `wait for <session>` | A named session has the next action (for example the review) |

- A worker ends its turn only for a question, or when the pull requests of all its tasks are open. That turn ends with `STATE: wait for <parent session>`.
- A worker runs each build and each full set in the foreground of its turn.
- A CI run is not a reason to wait.
- If two lines apply, use the first of: question, wait, done.

## Stop and ask

The worker stops and asks the parent in each of these cases:

1. The task, or the correction of a finding, needs a change of design, of a public API, of a file format, or a new mechanism that its text does not give.
2. A blocker is outside the repository.
3. A change is irreversible or dangerous.
4. A test must be disabled or ignored.
5. 3 runs of the full set in a row are red.
6. The pull request below a task in a chain is closed with no merge.

## The text of a task

The parent gives the worker only these items. The worker reads all other rules in this repository.

```text
Task: <what must be true after the change>
Why: <the reason, in one or two sentences>
Not in scope: <what the worker must not change>
Rules: AGENTS.md, docs/workflow.md, docs/testing.md
Done: the pull request into the trunk is open, and its text gives the result of the local gate
```

The text of a pull request has two parts, and no other part. Update part 1 after each round.

1. The result of the last full set: the counts and the commit. Add each failure that counts as passed, with its issue.
2. Each behavior change, one line for each: what a user of the code sees differently. This includes each difference from the task text.

## Non-goals

- No chain of pull requests without a need. Reason: each change of the pull request below starts a merge into each pull request above it.
- No local gate script. Reason: a script that is not a gate of `docs/testing.md` adds its own faults, and they stop work.
- No list of files or lines in a task text. Reason: each error in the list becomes a question or a review finding.
