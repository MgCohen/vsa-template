# Design: one bus or typed senders

Status: design discussion, not a decision. Date: 2026-11-29. Base: `main` at `f9675a1`.

## Summary

Recommendation: **one bus, `IBus`, in `Umpire.Messages.Contracts`, with two methods: `Send<T>(IMessage<T>)` and `Publish(IBroadcastMessage)`.** The message type selects the pipeline. The VSA rules stay rules on message types, and one new rule form, a rule on a member (`Publish`), replaces the folder `Contracts.Events.Publishing`.

- The typed senders give three things. One bus keeps two of them for free: the typed result and the pipeline selection. The third, the use rule "presenters do not publish", needs one new rule form.
- Most VSA rules about messages are already rules on message types, not on senders. They work with one bus and no change.
- The engine already records each call with the name of the method, in both fact readers. No rule reads it yet.
- The hub already routes by message type (`Pipelines.For(Type)`). The typed senders only add a hint (the handler base) that the hub does not need when each kind has its own message base.
- Migration: 3 sender interfaces, 3 implementations, about 24 call lines in the engine, 1 template file, about 30 test and fixture files, 7 docs.

## 1. What the typed senders give today

| What | Where | Kept by one `IBus`? |
|---|---|---|
| Typed result `Result<T>` | `ICommandSender.SendAsync<TResult>(ICommand<TResult>)`, `IRequestSender.SendAsync<TResponse>(IRequest<TResponse>)` | Yes. `Send<T>(IMessage<T>)` infers `T` from the message, as today |
| Pipeline selection | Each sender gives a handler base: `InProcessCommandSender` passes `typeof(CommandHandler<,>)`, `InProcessRequestSender` passes `typeof(RequestHandler<,>)` to `Pipelines.SendAsync`. `PipelineDefinition.Selects(handlerBase)` filters the pipelines | Yes, if each kind has its own message base (see 3). The untyped path `Pipelines.For(Type)` already does it with no handler base |
| Use rules | The sender is a type in a folder, so a use of the sender is a use of a part. `IIntegrationEventPublisher` is in `Contracts/Events/Publishing/` only so that `For<Presenters>().Denies<Contracts.Events.Publishing>()` can deny it | Partly. See 2 |

Why the hint exists: the default command pipeline and the default request pipeline both have the message type `IMessage` (`CommandHandlerServiceCollectionExtensions`, `RequestHandlerServiceCollectionExtensions`). So the message type alone cannot select one of them, and the sender gives the handler base. With `PipelineBuilder<ICommand>` and `PipelineBuilder<IRequest>`, the message type selects the pipeline, and the hint has no job.

`IMessageHub.SendAsync(object)` is already the generic bus, with no type safety: it returns `IMessageResult`, it takes any object, and it fails at run time if no pipeline or two pipelines have a handler. `LocalHost` and `OperationSends` use it.

## 2. The VSA rules with one bus

The engine checks type uses. A rule is on parts (folders): `For<A>().Uses<B>()` or `Denies<B>()`. Each fact is a `ReferenceFact(Target, Kind, Line, Column, Member, TargetMember)`. The analyzer reader (`engine/Entries/Analyzer/Facts/ReferenceReader.cs`) records a call as `Kind = Call`, `Target` = the type that declares the method, `TargetMember` = `Name(param types)`. It also records the type arguments of a generic call and the types of created objects and locals. The DLL reader (`engine/App/Plugins/Facts/Infrastructure/BodyUses.cs`) records the same call with `TargetMember` = the method name only. No rule and no query reads `TargetMember` today (only `FactParity` reads it).

Each rule of the list, with one bus:

| Rule today | Kind | With one bus |
|---|---|---|
| A presenter does not send a command. Presenters may use `Contracts.Requests` and `Contracts.Events`, not `Contracts.Commands` | Message type | Works. The presenter must name or create the command type, and that use is denied |
| An event handler does not send a request: `For<Handlers.Events>().Denies<Contracts.Requests>()` | Message type | Works, the same way |
| A module sends commands and events to another module: `ForHandlerParts(rules).Under<Feature>().Uses<Contracts.Commands>(Boundary.Open).And<Contracts.Events>(Boundary.Open)` | Message type | Works. The rule is on the command type of the other module, not on the sender |
| A module does not send a request of another module (requests are closed) | Message type | Works |
| A presenter does not publish: `For<Presenters>().Denies<Contracts.Events.Publishing>()` | Sender type | **Breaks.** A presenter uses event types (it handles them), so a rule on the message type cannot deny it. It needs a rule on the call |
| A host exposes only requests | Run time (`RequestConverter.Accepts`) | Works. It is not a use rule. `LocalHost.Begin` checks the converter for each typed send |
| `KernelParts.Messages` is denied to the domain, views, composition and contracts | Part | Works. `IBus` is in `MessagesParts.Contracts`. Handlers, presenters, contracts and infrastructure may use that part today. `Domain` may use only `Domain.Shared`, so `IBus` stays denied to the domain, as the senders are now |

Options for "presenters do not publish":

| Option | Cost | Opinion |
|---|---|---|
| A. Keep a thin facade `IEventPublisher` over the bus in `Contracts/Events/Publishing/` | None. The rule stays | Fine as a step. It keeps one sender name for one rule, which is the thing that the critique asks to remove |
| B. A member rule: `For<Presenters>().Denies<MessagesParts.Contracts>().Member(nameof(IBus.Publish))` (form to decide) | A new rule form in `RuleBook`, its data in the compiled definition, one new query in `Decision`, one model rule | **Recommended.** The facts exist in both readers. Match by the method name only, because the DLL form has no parameter list. It is also useful for other rules, for example "only the job handler calls `OperationLog.Skip`" |
| C. A rule on the call with its argument types ("no `Publish` with an `IntegrationEvent`") | A new fact: the type of each argument of a call. Both readers. The DLL reader must follow the IL stack | No. Too much for one rule. B gives the same result because `Publish` takes only broadcast messages |
| D. A code rule in `CodeCheck` (Roslyn, `VsaRule`) | A new compile fact (the calls), only in the compile job | No. It does not run on DLL facts (Unity reference folders, `umpire.check.references`), and it puts a layer rule outside the definition |

Evidence for B: `ReferenceReader.Used` adds `ReferenceKind.Call` with `Signature(method)`; for `bus.Publish(e)` on an interface, `Target` is `IBus` and `TargetMember` is `Publish(Umpire.Messages.Contracts.IBroadcastMessage)`. `BodyUses.OfReference` adds `DllUseKind.Call` with `Metadata.GetString(reference.Name)`, that is `Publish`. So the rule must compare the part before `(`.

## 3. Routing by message kind

Today a pipeline has a message type and handler bases (`HandlersOf`). The proposal: the message type of a pipeline selects it, and each kind has its own message base.

```csharp
public interface IMessage;
public interface IMessage<TResult> : IMessage;          // new
public interface IBroadcastMessage : IMessage;          // today it is not an IMessage

public interface ICommand<TResult> : ICommand, IMessage<TResult>;
public interface IRequest<TResponse> : IRequest, IMessage<TResponse> where TResponse : IResponse;
public abstract record IntegrationEvent : IBroadcastMessage;
```

Default pipelines: `PipelineBuilder<ICommand>` and `PipelineBuilder<IRequest>` in place of `PipelineBuilder<IMessage>`. Then `Pipelines.For(Type)` (the hub path) selects one pipeline with no handler base.

What changes, part by part:

| Part | Effect |
|---|---|
| `Pipelines.SendAsync(Type handlerBase, ...)` and `PipelineDefinition.Selects` | Removed. One send path: `For(Type message)`. The hub path already takes the narrowest pipeline that runs the message |
| Custom pipeline in the engine: `PipelineBuilder<IJobOperation>().HandlersOf(typeof(CommandHandler<,>)).Runner<OperationRunner>()` | Works. `IJobOperation` is narrower than `ICommand`, so the engine pipeline wins for each `JobOperation<T>`. Today the hub path rejects a message that two pipelines of the same width run; this case is not the same width |
| `OperationRunner`, `RecordOperation` | No change. They are parts of the pipeline, not of the sender |
| Hooks (`HooksOf`), validators (`ValidatorsOf`) | No change. They are per pipeline |
| Hub steps | No change. Each send already goes through the hub steps |
| Presenter pipeline and event pipeline, both on `IntegrationEvent` | No change. A broadcast already runs each matching pipeline (`BroadcastsOf`) |
| `RequestConverter` | No change. It finds requests by `RequestHandler<,>` implementations, and `Accepts` stays |
| `LocalRequests`, `LocalHost.SendAsync` | `LocalRequests` becomes `host.SendAsync<T>(IMessage<T>)` in the kernel; the converter still limits it to requests |
| `VsaUnitTest.Send` | Builds its own pipeline today. No change |
| `RecordingEventPublisher` (replaces the publisher in a unit test) | Becomes a hub step that records each `IBroadcastMessage`. Behavior change to decide: today the recording publisher stops delivery; a hub step can record and stop, or record and deliver |
| A message that is both `ICommand<T>` and `IRequest<T>` | The two `Send` overloads would be ambiguous; with one `Send<T>(IMessage<T>)` the hub finds two pipelines and fails at run time. Add a startup check, or a type rule (`Type<ICommand>().Denies...`), or let the pipeline count decide |

Handler bases or handler interfaces: this is a separate question. Routing by message type works with the current bases (`CommandHandler<,>`, `RequestHandler<,>`, `IntegrationEventHandler<>`). Do not mix the two changes.

## 4. Minimal design

```csharp
namespace Umpire.Messages.Contracts;

public interface IBus {
    Task<Result<T>> Send<T>(IMessage<T> message, CancellationToken ct = default);
    Task<Result<Unit>> Publish(IBroadcastMessage message, CancellationToken ct = default);
}
```

```csharp
namespace Umpire.Messages.Handlers;

sealed class Bus(IServiceProvider services) : IBus {
    public Task<Result<T>> Send<T>(IMessage<T> message, CancellationToken ct = default) =>
        services.GetRequiredService<Pipelines>().SendAsync<T>(message, services, ct);

    public Task<Result<Unit>> Publish(IBroadcastMessage message, CancellationToken ct = default) =>
        services.GetRequiredService<Pipelines>().PublishAsync(message, services, ct);
}
```

`Pipelines.SendAsync<T>(object, ...)` uses `For(Type)` and `EnvelopeResults.Of<T>`. `IMessageHub` stays for the untyped sends of a host (an `Operation` gives an `object`), or it becomes `IBus` plus one internal method.

Use in a slice:

```csharp
sealed class CreateNoteHandler(IBus bus, INotes notes) : RequestHandler<CreateNote, CreateNoteResponse> {
    public override async Task<Result<CreateNoteResponse>> HandleAsync(IEnvelope<CreateNote> envelope) {
        var note = notes.Add(envelope.Message.Title);
        await bus.Publish(new NoteCreated(note.Id));
        return new CreateNoteResponse(note.Id);
    }
}
```

Rules in `VsaArchitecture`:

```csharp
rules.For<Presenters>().Denies<MessagesParts.Contracts>().Member("Publish").Under<Kernel>();
```

The other message rules stay as they are.

What it removes:

- `ICommandSender`, `IRequestSender`, `IIntegrationEventPublisher` and their three `InProcess*` classes.
- The part `Contracts.Events.Publishing` and its folder.
- The handler base argument of `Pipelines.SendAsync` and `PipelineDefinition.Selects`.
- Two send paths in `Pipelines` become one (the typed and the untyped path share `For(Type)`).
- `Presenter(IRequestSender requests)` becomes `Presenter(IBus bus)`.

What it adds:

- `IMessage<T>`, `IBus`, `Bus`.
- One rule form on a member, with its query and a test in `tests/Architecture.Tests`.

## 5. Migration cost

Counted on `main` (`f9675a1`), C# files that name each sender:

| Type | Files | Production files |
|---|---|---|
| `ICommandSender` | 17 | 3 (`BuildJobHandler`, `CheckJobHandler`, `CompileJobHandler`), plus the pack |
| `IRequestSender` | 29 | 1 template (`SampleModulePresenter`), plus the pack (`Presenter`, `VsaUnitTest`) |
| `IIntegrationEventPublisher` | 23 | 0 outside the pack and the tests |
| `IMessageHub` | 6 | 3 in the kernel |

Call lines (`commands.SendAsync`, `requests.SendAsync`, `events.PublishAsync`, and so on): 24 in the engine, 10 in the fixtures, 23 in the tests. Docs that name a sender: `AGENTS.md`, `docs/architecture-rules.md`, `docs/composition.md`, `docs/handler-pipeline.md`, `docs/slice-layout.md`, `docs/presenter-events.md`, `docs/vocabulary.md`. The rule tests with `Contracts.Events.Publishing` (`VsaRulesTests`, `VsaAppTests` with `PublishPresenter` and `LazyPresenter`) change to the member rule.

The rename is mechanical. The real work is the member rule (definition API, compiled form, query, model rule, two tests) and the change of the default pipelines to `ICommand` and `IRequest`.

Order of the work:

1. Add `IMessage<T>`, `IBus` and `Bus`; make the senders call `Bus`. No rule change.
2. Change the default pipelines to `ICommand` and `IRequest`; remove the handler base path. Run the engine tests (the `IJobOperation` pipeline).
3. Add the member rule; move "presenters do not publish" to it; remove `Contracts.Events.Publishing`.
4. Move the call sites and remove the three senders.

## Update: one verb (after review by the owner)

The owner asked: why two methods? The bus needs one verb to put a message on it (`Send`) and one verb to listen (`Subscribe`). The result, the number of handlers, the parent layers and the rest are the configuration of the message kind.

This works, and it is simpler than section 4:

```csharp
public interface IBus {
    Task<Result<T>> Send<T>(IMessage<T> message, CancellationToken ct = default);
    IDisposable Subscribe<TMessage>(Func<IEnvelope<TMessage>, Task> listener) where TMessage : IMessage;
}

public abstract record IntegrationEvent : IMessage<Unit>;
```

`Send<T>` is generic only so that C# types the result. It is not a second verb. An event is an `IMessage<Unit>`.

The kind configuration replaces the senders and `IBroadcastMessage`. Each pack declares its kinds on the message base:

| Kind | Handlers | Result | Subscribers |
|---|---|---|---|
| `IRequest<T>` | exactly one | the handler result | no |
| `ICommand<T>` | exactly one | the handler result | no |
| `IntegrationEvent` | zero or more | `Unit` (or: the first failure) | yes |
| `IJobOperation` (engine) | exactly one, runner `OperationRunner` | the handler result | no |

This is the job of `PipelineBuilder<TMessage>` today, with two new settings: the handler count and the result rule. `Pipelines.PublishAsync` and `BroadcastsOf` become the case "zero or more".

`Subscribe` has two forms. A handler class is a static subscription: the scan finds it, as today. `bus.Subscribe<T>(...)` is a run-time subscription of a scope (a presenter, a view, a session of the spike), and its `IDisposable` ends it. The engine sees the call: the reader records `T` as a type argument of the call, so a rule on the message type also covers a run-time subscription.

The rule "presenters do not publish" becomes a rule on the message type, with no member rule: a presenter does not create an event. A presenter only receives events, so it never needs `new SomeEvent(...)`. The facts exist: both readers record a `Create` use of the event type (`ReferenceReader`, `BodyUses.CallKind`). The rule engine does not filter by use kind today, so the rule needs one option, for example `For<Presenters>().Denies<Contracts.Events>(Use.Create)`. That is smaller than a member rule, and it follows the idea that the message types drive the rules.

Open points of the one-verb form:

1. Where does the kind configuration live: in the kernel (run time) or in the definition (check time)? The handler count is also a check (`Has<T>`). One source is better; the engine could read the kind from the pack.
2. The result of an event with many handlers: `Unit`, the first failure, or all results.
3. A presenter that forwards a received event still sends an event. The create rule does not catch it. Probably rare enough.

## Open questions

1. Is `IBroadcastMessage` an `IMessage`? Today it is not. One bus with `Publish(IBroadcastMessage)` does not need it, but a hub step that takes `IMessage` would.
2. `IMessageHub` and `IBus`: one interface or two? A host needs an untyped send (an `Operation` converts to an `object`). Keep it internal, or keep `IMessageHub` for hosts only.
3. The form of the member rule: `.Member("Publish")`, `.Calls<IBus>(nameof(IBus.Publish))`, or a part for the member. The name match must not depend on the parameter list.
4. In a unit test, does a published event reach the handlers? Today `RecordingEventPublisher` stops it.
5. Is the result of `Publish` useful? Today it is the result of the first pipeline. The spike baseline returns nothing.
6. Does the spike work (session scope, #427, #428) need a scope argument on `Publish` (same session or other sessions)? If yes, it is a second method or an option of the message, not a second sender.
