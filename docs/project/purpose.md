# Purpose

[Back to the index](README.md)

Umpire keeps an app on its architecture. The architecture is typed C# code, and a rule engine checks the app against it in each build. Each finding goes to the build output, where a coding agent or a developer reads it and fixes it.

## The problem

AI coding agents write much of the code. An agent reads the build output, but it does not keep an architecture in mind across many changes. A person finds the drift late, in a review, when the fix costs more.

| Without Umpire | With Umpire |
|---|---|
| The architecture is in a wiki or in a head | The architecture is a definition in code |
| A reviewer finds a wrong use late | The build finds it at once |
| Each tool has its own config and output | One engine, one config, one report |
| Rules that a person must remember | Rules that a compile error shows |

## Who uses it

| User | Need | Status |
|---|---|---|
| Coding agents | Complete, exact findings in `dotnet build` output | Main user |
| The project owner | .NET and Unity apps that agents can change safely | Main user |
| Other .NET and Unity teams | The same, from a public package | After 1.0 (to confirm) |

Agents come first, and humans always: each output is readable by people, but no agent flow breaks for human comfort (G1 in `docs/requirements.md`).

## What Umpire ships

```mermaid
flowchart TD
    subgraph Core["Umpire core (vsa-template)"]
        K[Framework and kernel]
        E[Rule engine]
        T[umpire tool]
        P[VSA pack]
    end
    U[Unity package] --> K
    U --> E
    P --> K
    E --> P
```

| Part | Gives | Package |
|---|---|---|
| Framework and kernel | App start, hosts, message bus, modules | `Umpire`, `Umpire.Web`, `Umpire.Console` |
| Definition API | The architecture as typed code | `Umpire.Definition` |
| Rule engine | The checks, in the compiler and after the build | `Umpire.Engine` |
| VSA pack | Vertical Slice Architecture: kernel, layers, rules | `Umpire.Vsa`, `Umpire.Vsa.Definition` |
| `umpire` tool | New apps, modules and slices; `umpire check` | `Umpire.Cli` |
| Unity package | Umpire in Unity 6000.6 and later | `com.umpire.unity` |

VSA is the first architecture pack. The core and the engine stay generic, so another pack can use them (M9).

## Success

Umpire does its job when these statements are true:

- An agent makes a change, builds, and gets each architecture error in one run, with the fix in the message.
- A new app starts from one `umpire new app` command and passes its first check.
- The same module code runs on a .NET host and in a Unity player.
- The engine checks its own code with its own rules (M10).

## Non-goals

- No general code style tool. Reason: the built-in .NET analyzers and `.editorconfig` already do this.
- No runtime that hides the platform. Reason: Umpire gives hosts and extension points, and the platform stays visible.
- No manifest of modules or slices. Reason: a list goes out of date; the engine finds each part from folders and types (M5).

## Open questions

- Audience: is Umpire a personal stack for agent work, or a public product for other teams? The answer changes the 1.0 scope (nuget.org, docs for outside users).
- Name: "Umpire" is a working name. Is a final name necessary before 1.0?
- Repository name: `vsa-template` holds the Umpire core, not only a VSA template. Is a rename to `umpire` wanted?
