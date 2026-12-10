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
| 2 | Worker | Run the full set (`docs/testing.md`). Correct each failure, then run it again. A change of only documents needs no run |
| 3 | Worker | Push, and open the pull request into the trunk |
| 4 | Parent | Start one review agent at once |
| 5 | Worker | Correct the review findings in the same pull request, in one push. If the correction changes a file other than a document, run the full set again before the push |
| 6 | Parent | Merge when the review has no open finding, the last full set of the worker is green, and the last complete CI run of the trunk is not red |
| 7 | Parent | Read the CI run of the trunk after the merge. If it is red, see "Rules" |

The worker is the session that does the task. The parent is the session or the person that gave the task.

## Moments

| Moment | Gate |
|---|---|
| During the edits | None. The inner loop is permitted |
| Before each push | Full set, locally. A change of only documents needs no run |
| After the push | The review |
| After the merge | CI on the trunk. Nobody waits for it |
| Before a merge into `main` | The CI run of the trunk commit is green |

## Rules

- The full set runs on this machine in about 2 minutes, and CI needs about 9 minutes for the same tests. So the local full set is the gate for a push. CI is the net: it runs on each push to the trunk, it adds Linux and .NET 8, and it is the gate for the next merge and for `main`. A pull request has no CI run.
- A red CI run of the trunk stops other merges. Run its failed job again one time (`gh run rerun <run> --failed`). If it stays red, correct it first.
- The inner loop (`docs/testing.md`) is not a gate. Use it for a fast answer during the work.
- A second local full set of a commit that passed is not permitted. This applies to each script, each branch level and each session.
- One pull request has one review. The reviewer reads the diff against the task, and gives each finding with a file and a line.
- A review finding that is not a fault of the change goes to a GitHub issue, not into the pull request.
- Each pull request holds the `State/` files of its own build: after the build, `git status` shows no change in a `State/` folder. CI fails a commit if its build changes a `State/` file. Never edit a `State/` file by hand.
- If a `State/` file has a merge conflict, take either side. Then build again and commit the result.

Run this command one time in each clone. It turns on the merge driver of the facts files:

```bash
git config merge.facts-either.driver true
```

## Tasks in a chain

A task that needs unmerged work starts from the branch of that pull request. Each other task starts from the trunk. Use a chain only when the task cannot start from the trunk.

| Case | Rule |
|---|---|
| The base of the upper pull request | The trunk, as for each pull request |
| The review of the upper pull request | The parent gives the reviewer the diff against the branch below |
| The branch below changes | Merge it into the upper branch, with no rebase. Then run the full set again |
| The merge | From the bottom. The upper branch contains the merged head of the pull request below |
| The pull request below is closed with no merge | The upper worker stops and asks |
| A task that needs two open pull requests that are not one chain | Not permitted. Stop and ask |

## The state line

The last line of each turn of a session in a task is one state line. It says why the turn ended. A person does not write it.

```text
STATE: done
STATE: question for user
STATE: question for <session>
STATE: wait for <session or local run>
```

| Line | Meaning |
|---|---|
| `done` | This session has no open action, and it waits for nothing |
| `question for user` | Only the user can answer. A worker uses it when its parent is a person |
| `question for <session>` | A named session must answer. A "Stop and ask" case goes to the parent session |
| `wait for <session or local run>` | A named session has the next action (for example the review), or a run of this session is in progress |

- A worker that opened its pull request waits for the parent: `STATE: wait for <parent session>`.
- A CI run is not a reason to wait.
- If two lines apply, use the first of: question, wait, done.

## Stop and ask

The worker stops and asks the parent in each of these cases:

1. The task needs a change of design, of a public API or of a file format that the task text does not give.
2. A blocker is outside the repository.
3. A change is irreversible or dangerous.
4. A test must be disabled or ignored.
5. A gate does not pass after 3 correction rounds.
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

## Non-goals

- No chain of pull requests without a need. Reason: each change of the pull request below starts a merge and a second full set of each pull request above it.
- No local gate script. Reason: a script that is not a gate of `docs/testing.md` adds its own faults, and they stop work.
- No list of files or lines in a task text. Reason: each error in the list becomes a question or a review finding.
