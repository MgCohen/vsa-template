# Umpire project

These pages give the purpose, the intent and the roadmap of the whole Umpire project, across all its repositories. Read them before you plan work that touches more than one repository or more than one release.

Status: draft. The purpose and the intent wait for the confirmation of the project owner.

| Page | Answers |
|---|---|
| [purpose.md](purpose.md) | Why Umpire exists, for whom, and what it ships |
| [intent.md](intent.md) | The principles that each design decision obeys, and how the work is done |
| [roadmap.md](roadmap.md) | The milestones from today to 1.0, in each repository |

## The project at a glance

```mermaid
flowchart LR
    D[Architecture definition] --> E[Rule engine]
    C[App code] --> E
    E --> F[Findings in build output]
    F --> A[Agent or developer]
    A --> C
```

## Repositories

| Repository | Role | Main docs |
|---|---|---|
| `vsa-template` | Umpire core: framework, engine, tool, VSA pack | `AGENTS.md`, `docs/` |
| `vsa-unity` | Unity package `com.umpire.unity`, its tests and samples | `README.md`, `docs/` |
| `claude-plugins` | Agent tools for the work on Umpire | `README.md` |
| `vsa-consumer-dotnet` | Release check: a .NET app on the packages | `README.md` |
| `vsa-consumer-unity` | Release check: a Unity project on the UPM package | `README.md` |

This folder is the one home of the project pages. The other repositories link to it and do not copy it.

## Other documents

| Subject | Place |
|---|---|
| Requirements of the check system | `docs/requirements.md` |
| Terms | `docs/vocabulary.md` |
| The current phase and its decisions | `docs/handover/` |
| Rules for a session that does a plan | `docs/workflow.md` |
