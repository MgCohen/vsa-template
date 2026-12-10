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
| 2 | Worker | Run the full set (`docs/testing.md`) in rounds, as "Rounds" says. A change of only documents needs no run |
| 3 | Worker | Push, and open the pull request into the trunk |
| 4 | Parent | Start one review agent at once. It examines code and behavior |
| 5 | Worker | Correct all review findings in one round, in the same pull request |
| 6 | Parent | Merge when the review has no open finding of code or behavior, the last full set of the worker is green, and the last complete CI run of the trunk is not red |
| 7 | Parent | Read the CI run of the trunk after the merge. If it is red, see "Rules" |

The worker is the session that does the task. The parent is the session or the person that gave the task.

## Rounds

A round is: all changes, then one run, then all results.

| # | Step |
|---|---|
| 1 | Do all changes that you know: the edits of the task, or the corrections of all findings |
| 2 | Run the full set one time. Let it run to its end |
| 3 | Collect each failure of the run |
| 4 | Correct all failures that must be corrected. Then start the next round |

- One round has one run. Do not run after each edit, each commit or each push.
- A commit and a push are free. The run comes one time, after the last commit of the round.
- Make the commits of a round as in normal work: one commit for each group of changes that have one purpose (an area, a step of the task, or findings with one cause). Each commit is easy to find and to revert.
- Do not make one commit for each file, and do not make one commit for all changes of the round. The exception is a round that is small: one file, or a few findings.
- Do not run again if no file other than a document changed after the last run.
- Stop when a run gives no new failure. A failure that stays on purpose is named in the pull request text.
- After 3 rounds with new failures, stop and ask.
- The review has the same form: it gives all its findings in one list, and the worker corrects all of them in one round.

## Moments

| Moment | Gate |
|---|---|
| During the edits | None. The inner loop is permitted |
| At a commit or a push | None |
| Before the pull request opens, and at the end of each round of corrections | The run of the round is green for the head commit. A change of only documents needs no run |
| After the pull request opens | The review |
| After the merge | CI on the trunk. Nobody waits for it |
| Before a merge into `main` | The CI run of the trunk commit is green |

## Rules

- The full set runs on this machine in about 2 minutes, and CI needs about 9 minutes for the same tests. So the local full set is the gate for a pull request. CI is the net: it runs on each push to the trunk, it adds Linux and .NET 8, and it is the gate for the next merge and for `main`. A pull request has no CI run.
- A red CI run of the trunk stops other merges. Run its failed job again one time (`gh run rerun <run> --failed`). If it stays red, correct it first.
- The inner loop (`docs/testing.md`) is not a gate. Use it for a fast answer during the work.
- A second local full set of a commit that passed is not permitted. This applies to each script, each branch level and each session.
- One pull request has one review. The reviewer reads the diff against the task, and gives each finding with a file and a line.
- The review examines code and behavior. It does not report the wording of a document, of a code comment or of the pull request text. It reports one type of text fault: a behavior change that the pull request text does not name.
- A finding that changes no behavior (a comment, a name of a test, an empty line) does not get its own round. The worker corrects it in its next round, or in the next task of the chain.
- The documents get one pass at the end of a group of tasks: one pull request that searches the documents for each name that the group removed or renamed, and corrects them. It needs no run.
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
| The branch below changes | Merge it into the upper branch, with no rebase. The next round of the upper branch tests the merge: do not run only for the merge |
| The upper branch has no round left, and the merge brought a change of code | Run the full set one time before the merge of the upper pull request |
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

- A worker that opened its pull request waits for the parent: `STATE: wait for <parent session>`.
- A worker ends a turn only for a question, or when all its tasks are done. It runs each build and each full set in the foreground of its turn.
- A worker with more than one task does not end its turn between two tasks.
- A CI run is not a reason to wait.
- If two lines apply, use the first of: question, wait, done.

## Stop and ask

The worker stops and asks the parent in each of these cases:

1. The task needs a change of design, of a public API or of a file format that the task text does not give.
2. A blocker is outside the repository.
3. A change is irreversible or dangerous.
4. A test must be disabled or ignored.
5. A gate does not pass after 3 rounds.
6. The pull request below a task in a chain is closed with no merge.
7. The task needs much more code or work than its text says.

## The text of a task

The parent gives the worker only these items. The worker reads all other rules in this repository.

```text
Task: <what must be true after the change>
Why: <the reason, in one or two sentences>
Not in scope: <what the worker must not change>
Rules: AGENTS.md, docs/workflow.md, docs/testing.md
Done: the pull request into the trunk is open, and its text gives the result of the local gate
```

The text of a pull request has two parts, and no other part:

1. The result of the last full set: the counts and the commit.
2. Each behavior change, one line for each: what a user of the code sees differently. This includes each difference from the task text.

## Non-goals

- No chain of pull requests without a need. Reason: each change of the pull request below starts a merge into each pull request above it.
- No limit of one run for each task. Reason: a correction of code needs a new run. The rule is one run for each round.
- No local gate script. Reason: a script that is not a gate of `docs/testing.md` adds its own faults, and they stop work.
- No list of files or lines in a task text. Reason: each error in the list becomes a question or a review finding.
