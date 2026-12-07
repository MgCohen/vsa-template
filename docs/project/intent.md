# Intent

[Back to the index](README.md)

This page gives the principles that each Umpire design decision obeys, and how the work on Umpire is done. The full list of requirements for the check system is in `docs/requirements.md`. This page gives only the principles for the whole project, and links to the source of each one.

## Product principles

| Principle | Meaning | Source |
|---|---|---|
| One definition | The architecture definition is the one source of truth. All other forms come from it | M3 |
| One engine | All checks run through one engine and one entry, with one config and one finding shape | M2, K0 |
| Findings in the build | Each finding is in the build output that an agent reads | M1 |
| Typed, no strings | The definition is C# code with types, not text or regular expressions | W10 |
| No manifest | The engine finds modules, slices and types from folders and base types | M5 |
| Generic core | Pack ideas stay in packs. The core and the engine work for any pack | M9 |
| Small footprint | An app gets few Umpire files and few DLLs | W1, W12 |
| Unity in mind | The core obeys the Unity limits; Unity design stays in `vsa-unity` | R1, G2 |
| Self check | The engine and the tool are VSA apps, and they pass their own check | M10 |

## How to judge an idea

```mermaid
flowchart TD
    I[New idea] --> M{Breaks a Must?}
    M -->|yes| R[Reject]
    M -->|no| W{Fits Want or Avoid?}
    W --> K[Rank it up or down]
    K --> S[Keep it with reason and come-back note]
```

An idea that breaks no Must stays on record, ranked, with its reason and a "come back if" note (G6).

## How the work is done

| Rule | Detail |
|---|---|
| Agents do the work | Sessions write the code, the tests and the docs. Heavy work goes to a separate session with its own container |
| The owner decides design and policy | Agents decide technical questions. Agents ask the owner about design, policy and each merge of rules, analyzers or public API |
| Small PRs in stacks | One plan step for each PR, inside the limits of `docs/workflow.md` |
| Independent review | A reviewer that did not write a diff reviews it |
| One language for prose | All prose is ASD-STE100 Simplified Technical English |
| Decisions keep the words of the owner | Each decision is on record with its date, in `docs/handover/` |
| Breaking changes are free before 0.1.0 | Previews publish on each merge to `main` |

## Where each concern lives

| Concern | Repository |
|---|---|
| Framework, engine, tool, VSA pack | `vsa-template` |
| Unity design: views, IL2CPP, Unity files, the UPM package | `vsa-unity` |
| Agent tools: orchestrator, writing style, worktrees, trackers | `claude-plugins` |
| Proof that the shipped packages work | `vsa-consumer-dotnet`, `vsa-consumer-unity` |

A repository does not push to another repository. A need of one repository becomes an issue in the other, with the label `from: <repository>`.

## Non-goals

- No custom container interface. Reason: `IServiceCollection` and `IServiceProvider` are the standard, and Umpire builds on them.
- No baseline file and no rule tags before 0.1.0. Reason: the check system must be stable first (#474, #475).

## Open questions

- Is `claude-plugins` part of the Umpire project, or a separate track that only supports it?
