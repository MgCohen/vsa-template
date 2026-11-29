# Public API shapes

This file is the index of the base shapes of the Umpire public API. A shape is what a user writes and what the user gets back. The full cases, with their code, variants and guidelines, are on the page [Umpire API shapes](https://claude.ai/artifact/YAxSZSP9UHwYk4HK2Q1QCZ) (a private page). Before you add or change a public API, find its case there, and change the case in the same work.

## Kinds of case

| Kind | What it shows | Parts |
|---|---|---|
| API | A call | Purpose, call site, input, output, variants, guidelines, source |
| Shape | A type that a user writes | Purpose, structure, register, resolve and use, variants, guidelines, source |

## Status

| Status | Meaning |
|---|---|
| Approved | We agree on the shape. It can still change, but flag each change and discuss it first. |
| Proposed | One of us proposed or changed the shape, and we have not discussed it together yet. It does not say if the code exists. |
| Undefined | Not approved. We must discuss the shape. |

A case that uses a framework type that is not in the code names that type under Source as "Not implemented yet".

## Cases

Each case is in the tab of its concern, not of its package. The statuses are from 2026-11-29. The page has the current statuses.

### Core: the app, the hosts, the modules and the messages

| Kind | Case | Status |
|---|---|---|
| API | Run an app | Approved |
| API | Build an app | Proposed |
| API | Start an app | Proposed |
| API | Stop an app | Proposed |
| API | Send a message to an app | Proposed |
| API | Scan the app types | Proposed |
| API | Read .umpireconfig | Proposed |
| API | Add a pipeline | Undefined |
| API | Replace a service | Undefined |
| Shape | App | Approved |
| Shape | Module | Approved |
| Shape | Step | Undefined |
| Shape | Host | Undefined |
| Shape | Platform host | Undefined |
| Shape | Validator | Undefined |

### VSA: VSA and its parts, including transports and views

| Kind | Case | Status |
|---|---|---|
| API | Send a request | Approved |
| API | Send a command | Approved |
| API | Publish an event | Proposed |
| Shape | Message | Proposed |
| Shape | Handler | Approved |
| Shape | Presenter | Proposed |
| Shape | View | Proposed |

### Engine: the check and the definition API

| Kind | Case | Status |
|---|---|---|
| API | Run the check | Proposed |
| API | Add a part | Approved |
| API | Add a block | Approved |
| API | Add a rule | Approved |
| API | Set the defaults | Approved |
| Shape | Architecture | Approved |
| Shape | Concept | Approved |
| Shape | External | Approved |
| Shape | Check entry | Proposed |

## Rules for a case

1. Find the shape: what the user writes and what the user gets back. Ignore the steps in the middle.
2. Select the kind: a call is an API case, and a type that the user writes is a shape case.
3. Start from the code that exists, and name the files that you read under Source. A snippet does not need to compile: a shape can differ from the code, or not exist yet.
4. Variants are only other forms of the same call or type: another input or output form, a group form, or sugar for the same thing. A call that does another job, a test, a step or setup is not a variant.
5. Leave out a part that has no real content.

The page gives the full rules for each part.

## Open questions

- Ack in place of Unit: a publish gives `Result<Ack>`. Does an event handler also return it, or does a publish need a more detailed result?

## Decided, to do later

- One generic bus with `Publish` and `Subscribe<T>`, from another session. The cases that use `IMessageBus` change when the bus exists.
- A module adds the pipeline that it cares about, and the bus resolves each pipeline from the container.
- `app.Send` works on each host. The app has one entry point (Send) and one exit point (Listen) to the bus.
- Research for later: a typed client for apps that a library exposes (#429), and types in packages that do not match their concern (#433).
