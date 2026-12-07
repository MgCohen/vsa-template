# Roadmap

[Back to the index](README.md)

Umpire is in preview (`0.2.0-preview.*` packages, `0.1.0-preview.*` Unity package). The next goal is 0.1.0: a stable check system, a reviewed public API and green consumers. This page gives the milestones to 1.0. The detailed plan of each phase stays in its own place (see "Sources").

## Milestones

```mermaid
flowchart LR
    A[M1 Cleanup] --> B[M2 Reviews]
    B --> C[M3 Release 0.1.0]
    C --> D[M4 Unity parity]
    C --> E[M5 After 0.1.0]
    D --> F[M6 1.0]
    E --> F
```

| Milestone | Goal | Exit condition |
|---|---|---|
| M1 Cleanup | One clean check system with no repeated code | The stacks of the cleanup roadmap are on `main` |
| M2 Reviews | The core message, Host rule, names, API and DLL set are final | Each review has a recorded decision |
| M3 Release 0.1.0 | First stable version | Tag `v0.1.0`, consumers green |
| M4 Unity parity | Unity apps get the same checks as .NET apps | Engine findings in the Unity Console |
| M5 After 0.1.0 | Rule features that need a stable base | Selected by the owner after 0.1.0 |
| M6 1.0 | Public, stable product | To confirm with the owner |

## M1 Cleanup (current)

The cleanup roadmap v5.1 runs as stacks of small PRs in `vsa-template`: CL1 (the engine checks the framework blocks, CI on each PR), CL2 (one owner for each path and name helper) and OP (operation codes and core request types).

- K5, the definition follow-ups, comes before the code cleanup review: State/ content, PDB removal, then the K5 build (streams A, B and C).
- Each PR is a step of the plan. The owner decides each merge of rules, analyzers or public API.

## M2 Reviews

The order to 0.1.0 (answers of 2026-12-02, `docs/handover/open-questions.md`):

1. Code cleanup review.
2. Core message review: `Operation`, `Effect` and a core request (#472).
3. Base Host rule (#74).
4. Names: R7 renames and the layer rename (#327).
5. Final definition API review (#473).
6. DLL count review: fewer third-party DLLs (#247).

The owner decided steps 1 and 6 and their place. The order of steps 2 to 4 is a proposal.

## M3 Release 0.1.0

```mermaid
flowchart LR
    T[Tag v0.1.0] --> P[Packages and archive]
    P --> D[vsa-consumer-dotnet]
    P --> U[vsa-unity update]
    U --> C[vsa-consumer-unity]
```

- Publish the packages and the release archive.
- Update each consumer to the release on the owner's computer. Each consumer passes its checks.
- `vsa-unity` updates its archive paths and its host code to the app builder.

## M4 Unity parity

| Item | Issue |
|---|---|
| Run the engine from Unity, findings in the Console | vsa-unity #8, #98 |
| IL2CPP: struct type arguments and a bare `LocalHost` | vsa-template #477 |
| Stripping keeps `[AutoRegister]` constructors | vsa-unity #95 |
| A Unity architecture with views | vsa-unity #71 |
| VContainer bridge | vsa-unity #90 |
| Core DLLs as a UPM package | vsa-unity #96 |

## M5 After 0.1.0

| Theme | Issues |
|---|---|
| Rule features: baseline, rule tags, auto fix | #474, #475, #454 |
| VSA layer shape and placement option | #299, #351 |
| Hosts and events between processes | #409 |
| Analyzer load on other compilers | #240 |
| Docs and templates for agents | #261 |

## M6 1.0

The scope is not decided. Candidates from the current records:

- Publish to nuget.org when the package set is final (K4, Q7).
- A final product name.
- A second architecture pack, to prove the generic core.

## Agent tools track

`claude-plugins` grows with the needs of the work above. The next item is #507 in `vsa-template`: move the workflow rules of `docs/workflow.md` into the orchestrator flow.

## Sources

| Plan | Place |
|---|---|
| Current phase, decisions, queue | `docs/handover/` |
| Plan of the review and unify phase | Page "Review and Unify Plan" |
| Unity layout and release levels | `vsa-unity/README.md`, `vsa-unity/docs/layout-plan.md` |
| Tracker | Page "Umpire tracker" |

## Open questions

- 1.0: what is the scope, and is there a target date?
- M4: must Unity parity come before 1.0, or can it come after?
- Is a second architecture pack part of 1.0?
