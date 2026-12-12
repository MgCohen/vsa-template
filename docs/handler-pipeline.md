# The handler pipeline

The bus is a router: it owns each pipeline and each behaviour, and it runs each published message through the pipelines of its handlers. A message has one response and one responder at most, and any number of reactions. Validators and hooks run by their trigger scope in each pipeline that the message reaches.

App code has one way in: `IBus.Publish(message)`. An app that defines no pipeline gets the default pipeline of the bus, which takes each behaviour.

## The bus

```csharp
public interface IBus {
    Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);
    Task<Result> Publish(IMessage message, CancellationToken ct = default);
}
```

| Type | Project | Use |
|---|---|---|
| `IMessage` | Umpire.Messages.Contracts | A message with no response. `Publish` returns `Result` |
| `IMessage<TResponse>` | Umpire.Messages.Contracts | A message with one response. `Publish` returns `Result<TResponse>` |
| `ICommand`, `ICommand<TResult>` | Umpire.Messages.Contracts | A command: `ICommand` is the marker, `ICommand<TResult>` is an `IMessage<TResult>` |
| `IRequest`, `IRequest<TResponse>`, `IResponse` | Umpire.Messages.Contracts | A request. `TResponse` is an `IResponse` |
| `IEvent` | Umpire.Messages.Contracts | An event: an `IMessage` |
| `IntegrationEvent` | Umpire.Vsa (`Events/`) | The VSA event: an abstract record that is an `IEvent` |

| Rule | Detail |
|---|---|
| One bus for each scope | `IBus` is scoped. A publish runs in the scope of its bus, and each behaviour comes from that scope. Inject `IBus` in a handler, a presenter or a view |
| Hosts | A host reads its input with the serializer (`ISerializer`) and publishes the message by its type (`Bus.PublishObject`). That untyped way in is internal to the hosts |
| Blocking | `Publish` returns a task. Do not block on it (`.Result`, `.Wait()`) on the thread of a client, for example a Blazor circuit or the Unity main thread |

### The context of a scope

Each scope has a `ScopeContext` with an optional `SynchronizationContext`. If a scope has one and a publish starts on another thread, the bus posts the whole publish to that context. The task of `Publish` completes when the run ends. Thus a publish from a timer, a background loop or a library with `ConfigureAwait(false)` runs on the thread of its client.

| Host | Context of a scope |
|---|---|
| `WebHost` with views | The context of the Blazor circuit, set when the circuit opens |
| vsa-unity | The main thread |
| `/api`, the console, a plain test | None: a publish runs where it starts |

An app or a test can set or replace it: `scope.ServiceProvider.GetRequiredService<ScopeContext>().Context = context`.

## Behaviours

A behaviour is a class that the bus runs for a message. Each kind implements `IBehaviour`, which has `Scope` and `Priority`.

| Kind | Base | It does |
|---|---|---|
| Handler | `IHandler<TMessage>`, `IHandler<TMessage, TResponse>`, a handler base | Handles the message and returns `Result` or `Result<TResponse>` |
| Validator | `Validator<TMessage>` | Returns `Error?`. An error rejects the message |
| Before hook | `BeforeHook<TMessage>` | Returns the message: the same one, or a copy made with `with` |
| After hook | `AfterHook<TMessage>`, `AfterHook<TMessage, TResponse>` | Gets the message and its outcome. Returns nothing |

- A handler with a response is a responder. A handler with no response is a reaction.
- A behaviour of a type runs for each message that is that type: `AfterHook<ArenaCommand<int>, int>` sees each move, and `AfterHook<StrikeCommand, int>` sees only strikes.
- The type scan finds each concrete behaviour of the app: the bases have `[AutoRegister]`. Open generic behaviours close for each message, with a check of their constraints.
- The name of a hook ends with `Hook`. A hook binds to the part `Hooks` of the definition. Module code uses only the bases, not `IBeforeCall` or `IAfterCall`.
- `Scope` and `Priority` of a behaviour are constant. The bus reads them one time for each pipeline and message type, from the first instance.

```csharp
sealed class ArmorHook : BeforeHook<StrikeCommand> {
    public override Task<StrikeCommand> BeforeAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult(envelope.Message with { Damage = Math.Max(0, envelope.Message.Damage - 1) });
}
```

### Trigger scope

| `TriggerScope` | A validator or a hook runs |
|---|---|
| `EachHandler` | Around each handler of a pipeline. The default |
| `EachPipeline` | One time in each pipeline that the message reaches |
| `EachPublish` | One time for each publish: before the first pipeline, after the last |

- The value comes from the behaviour (`Scope`), then from the pipeline (`.Scope(...)`), then from the default `EachHandler`.
- Each handler base sets `Scope` to `EachPublish`. A handler has no other scope.
- A validator of a wide scope runs before the before hooks of the same scope.
- An after hook gets the outcome of its scope: of its handler, of its pipeline, or of the publish.

### Priority

`Priority` is an `int`, default 0. The highest priority runs first. At the same priority, a behaviour of a narrower message type runs first, then the order of registration.

### Handlers

| Handler base | Project | Contract |
|---|---|---|
| `CommandHandler<TCommand, TResult>` | Umpire.Vsa | `IHandler<TCommand, TResult>` |
| `RequestHandler<TRequest, TResponse>` | Umpire.Vsa | `IHandler<TRequest, TResponse>` |
| `IntegrationEventHandler<TEvent>`, `IIntegrationEventHandler<TEvent>` | Umpire.Vsa | `IHandler<TEvent>` |

```csharp
sealed class StrikeHandler : CommandHandler<StrikeCommand, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult<Result<int>>(envelope.Message.Damage);
}

sealed class RangHandler(RingLog log) : IntegrationEventHandler<Rang> {
    public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
        log.Add(envelope.Message.Bell);
        return Done;
    }
}
```

- The bus calls the handler through the contract of its message type, not the run-time type of the message. Thus one class can handle many message types, for example a presenter.
- A handler of a base message type also handles each derived message.
- `IHandler` declares no member of its own: it has only `Scope` and `Priority` from `IBehaviour`. A class that implements only `IHandler` is not a handler. The type scan ignores it, and `.Handlers(...)` stops with an error.

#### Open handlers

The message closes an open handler. For `AskConfirm : JsCommand<bool>`, the bus reads `bool` from the base chain and closes `JsCommandHandler<bool>`, with a check of the constraints. Open validators and open hooks close the same way.

- The open class can have more than one type parameter, and its message type can nest them, for example `PutHandler<T> : CommandHandler<Put<T>, int>`. `OpenGenerics.Unify` solves the parameters.
- If a type parameter of the handler is not in its message type, the start stops.
- A message can implement one generic interface two times, for example `IWrap<int>` and `IWrap<string>`. Then an open handler of `IWrap<T>` closes for each one.
- If a message does not meet a constraint of the open handler, the error names the handler, the message and the constraint.
- In Unity (IL2CPP), the `[AutoClose]` types make the closed types exist at build time (`docs/composition.md`). The JS commands are in `docs/js-interop.md`.

## Pipelines

A pipeline is a `PipelineBuilder<TMessage>`, or a `PipelineBuilder(typeof(TBase<>))` for an open generic base. It takes the behaviours that its filters accept, for each message that is its type.

| Filter | Use |
|---|---|
| `.Where<TKind, TBase>()` | Behaviours of the kind `TKind` must derive from `TBase` or implement it |
| `.Filter<TKind>(test)` | Behaviours of the kind `TKind` must pass the test |
| `.Where<IMessage, TBase>()` | Only messages that are `TBase` use the pipeline |

`TKind` is `IHandler`, `IValidation`, `IBeforeCall`, `IAfterCall`, `IBehaviour` (each kind) or `IMessage`. A pipeline with no filter for a kind is a catch for that kind. A match wins over a catch. Two pipelines of one type need different filters.

`Where<TKind>(type)` refuses a type that is not a filter of that kind, with an `ArgumentException` that names the fix. A filter type is one of these:

- A type that implements `TKind`, a marker interface or a base class that is not sealed.
- An open generic base of `TKind` with the message as its first type parameter. A handler base can have one more type parameter, the response.

An open generic marker type, for example `IMarker<>` that does not implement `TKind`, is refused.

### Which pipeline takes a handler

Each handler goes to one pipeline, the owner. The bus selects it in this order:

1. The candidates: each pipeline whose type the message has and whose filters accept the handler.
2. The nearest type: a candidate stays if no other candidate has a narrower type.
3. A pipeline of a class type wins over a pipeline of an interface.
4. A match wins over a catch.
5. If more than one candidate stays, the start stops with an error that names them. Two unrelated types of the same sort (two classes, or two interfaces) are a tie.

If no candidate is left, the handler goes to the default pipeline. Validators and hooks have no owner: each one runs in each reached pipeline whose filters accept it.

### The default pipeline

The bus makes a default pipeline of `IMessage` with no filter. It takes each handler that no other pipeline takes, and it always runs last.

| Setting | Effect |
|---|---|
| None | The default pipeline of `PipelineDefinition.Default()` |
| `services.AddDefaultPipeline(new PipelineBuilder<IMessage>()...)` | Replaces the default pipeline. Its type is `IMessage` |
| `services.WithoutDefaultPipeline()` | No default pipeline. A behaviour that no pipeline accepts stops the start, and the error names each fix |

### The pipelines of VSA

| Pipeline | Type | Filter | Settings |
|---|---|---|---|
| Requests | `IRequest<>` | None | None |
| Commands | `ICommand<>` | None | None |
| Events | `IntegrationEvent` | None: a catch | None |
| Presenters | `IntegrationEvent` | `Where<IBehaviour, Presenter>()` | `.AcrossScopes()` |

The presenter pipeline is a match for a presenter, so a presenter goes there and not to the event pipeline. It refuses each validator and hook that is not a presenter. See `docs/presenter-events.md`.

## The publish flow

```mermaid
flowchart TD
    A[Find each handler of the message] --> B{Two nearest responders?}
    B -->|yes| X[Throw: tie]
    B -->|no| C[Take the nearest responder and the reactions]
    C --> D[Order the reached pipelines]
    D --> E[EachPublish validators and before hooks]
    E --> F[Run each pipeline: EachPipeline, then EachHandler around each handler]
    F --> G[EachPublish after hooks]
    G --> H[Return the response, or Result]
```

| Rule | Detail |
|---|---|
| Nearest responder | A responder stays if no other handled type of the message is narrower. Two responders of unrelated types are a tie, also a class and an interface: the start stops, and a publish of a type that the start did not see throws. For two pipelines, a class wins over an interface (step 3 of "Which pipeline takes a handler") |
| One response type | A message type has one response type. Two response types through two bases stop the start |
| Reactions | All of them run. A message with a response and only reactions does not run: the publish gives `message.no_handler` |
| No handler | The publish gives the error `message.no_handler`, for each kind of message |
| Order of pipelines | The default pipeline always runs last, also with a higher priority. The other pipelines: highest priority, then the narrower type, then the order of `AddPipeline` |
| Default pipeline | If the message reaches another pipeline, the default pipeline runs only the responder, if the responder is there. The reactions of the default pipeline do not run |
| Validators and hooks | Each reached pipeline runs the validators and hooks of the message that its filters accept. The default pipeline runs them too, also around a responder that is only there |
| Order of handlers | In a pipeline, highest priority first |
| Order in a scope | The validators of a scope run first. No behaviour of a scope runs before its validators |
| No run | A publish with no handler or with a tie runs no behaviour. An `EachPublish` hook does not run for it |

### The envelope and the message

The bus makes one envelope at the entry. It holds the original message and the current message. A before hook replaces the current message, and each later pipeline gets that message. A pipeline with `.FromOriginal()` gets the original message.

A handler that publishes starts a full inner run inside its own run. The inner envelope gets the running envelope as its `Parent`.

### A reject

A validator or a before hook rejects the message with an error (`envelope.Reject(error)` in a hook). The reject ends the publish, and the publish returns the error. The after hooks of each scope that started still run.

A reject is the only way to stop a message before its handler. No behaviour ends a run with success before the handler. To skip a handler, use a filter of the pipeline or a condition in the handler.

### A throw

| `ThrowStop` | A throw of a reaction | A throw of the responder |
|---|---|---|
| `Handler` (default) | An error in the result. The next handler runs | Goes to the caller |
| `LocalRun` | Stops the run of this pipeline. The next pipelines run. The publish gives the error, unless a responder in another pipeline gives the value | Stops the run of this pipeline. The publish gives the error |
| `Publish` | Stops the publish and goes to the caller | The same |

- `services.StopOnThrow(...)` sets the default of the bus. `.StopOnThrow(...)` on a builder sets it for one pipeline.
- A cancellation stops the run.
- Each after hook runs, also when an earlier after hook throws. An after hook that throws ends the run: the first exception goes to the caller.

### Start checks

The start checks each message and handler of the modules (the namespaces of the module classes).

| Check | Default | Key in `.umpireconfig` |
|---|---|---|
| A tie of two nearest responders | Error | None |
| Two response types | Error | None |
| A tie of two pipelines for one handler | Error | None |
| A behaviour that no pipeline accepts, with no default pipeline | Error | None |
| A message with no handler | Warning | `umpire.messages.no_handler` |
| A message whose handlers are only in the default pipeline | Info | `umpire.messages.only_default` |

A level is `off`, `info`, `warning` or `error`, for example:

```toml
[umpire.messages]
no_handler = "error"
```

## Envelope and result

The envelope is what is sent. The bus makes it, and each behaviour of the run gets it. The result is what comes back. The handler makes it, and the bus adds the envelope.

| Type | Project | Members |
|---|---|---|
| `Envelope`, `IEnvelope<TMessage>` | Umpire.Messages.Contracts | `Id`, `Parent` and `Depth` (the call chain), `State`, `Stage`, `Cancellation`, `Services`, `Items`, `Error`, `Result`, `Message`, `Original` |
| `Result`, `Result<T>` | Umpire.Messages.Contracts | `IsSuccess`, `Error`, `Envelope`, and `Value` for `Result<T>`. It converts from a `T` and from an `Error` |
| `Unit` | Umpire.Messages.Contracts | A value with no data |

| State | When |
|---|---|
| `Listed` | The runner keeps the envelope. It has not run yet |
| `Running` | The run started |
| `Accepted` | The handlers ran. The result can still have an `Error` |
| `Rejected` | A validator or a before hook rejected the message |
| `Faulted` | An exception. The after hooks run, then the exception goes to the caller |

Each envelope gets the next `Id` of one counter of the process. Domain code does not see results or envelopes.

## Define a pipeline

```csharp
public sealed class ArenaModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>)));
}
```

| Member | Use |
|---|---|
| `new PipelineBuilder<TMessage>()`, `new PipelineBuilder(typeof(TBase<>))` | A pipeline for each message that is this type. A type that is not a message stops `AddPipeline` |
| `.Where<TKind, TBase>()`, `.Where<TKind>(type)`, `.Filter<TKind>(test)` | The filters. See "Pipelines" |
| `.Scope(TriggerScope)` | The trigger scope of the validators and hooks of this pipeline that set none |
| `.SetPriority(int)` | The priority of the pipeline. Default 0 |
| `.StopOnThrow(ThrowStop)` | What a throw stops in this pipeline. Default: the setting of the bus |
| `.FromOriginal()` | The run gets the original message, not the message that a before hook of an earlier pipeline replaced. Default: the current message |
| `.AcrossScopes()` | After the run in the scope of the publish, the router runs this pipeline in each other joined scope, with no wait (`docs/presenter-events.md`, "Scopes"). Not a filter |
| `.Runner<TRunner>()` | The runner. Default: `InlineRunner` |
| `.Handlers(typeof(A), typeof(B))` | These handlers join the pipeline. On a pipeline of `Build`, only they run |
| `.Build(services)` | A `Pipeline` out of the bus. `pipeline.SendAsync<TResult>(message)` runs a message of its type |
| `services.AddPipeline(builder)` | Adds the pipeline to the bus |

| Bus setting | Use |
|---|---|
| `services.StopOnThrow(ThrowStop)` | The throw setting of each pipeline that sets none. Default: `ThrowStop.Handler` |
| `services.AddDefaultPipeline(builder)` | Replaces the default pipeline. Its type must be `IMessage`, else `ArgumentException`. It still runs last |
| `services.WithoutDefaultPipeline()` | No default pipeline. A behaviour that no pipeline accepts stops the start |

### Runners

| Runner | Behavior |
|---|---|
| `InlineRunner` | The default. Each publish runs at once. A publish from a behaviour runs inside the run of its parent |
| A custom `IRunner` | `RunAsync(envelope, run)` decides when `run` starts, for example in a `try` block that records a fault (the `OperationRunner` of the engine) |

A `Publish` task completes when its own message has run. Runners that keep a message in a queue until a later start, for example one time in each frame of a game loop, belong to the `vsa-unity` package.

## Projects

| Project | Types |
|---|---|
| Umpire.Messages.Contracts | `IMessage`, `IMessage<T>`, `ICommand`, `IRequest`, `IEvent`, `IBus`, `IBehaviour`, `IHandler`, `TriggerScope`, `IEnvelope`, `Envelope`, `EnvelopeState`, `EnvelopeStage`, `Result`, `Result<T>`, `Error`, `Unit`, `IMessageResult` |
| Umpire.Kernels (`src/framework/Kernel/Messages/`, namespace Umpire.Messages.Handlers) | `PipelineBuilder`, `Pipeline`, `Pipelines`, `ScopeContext`, `MessageChecks`, `ThrowStop`, `IRunner`, `InlineRunner`, `Validator<T>`, `BeforeHook<T>`, `AfterHook<T>`, `AfterHook<TMessage, TResponse>`, `IValidation`, `IBeforeCall`, `IAfterCall`, `AddPipeline`, `AddBus` |
| Umpire.Vsa (`Commands/`, `Requests/`, `Events/`, `Presenters/`) | The handler bases, `IntegrationEvent`, and the pipelines of each kind |

The bus is in the kernel, in `src/framework/Kernel/Messages/`, with the folders `Bus/`, `Pipeline/`, `Runners/`, `Stages/` and `Envelopes/`. In a definition, the bus is the part `KernelParts.Messages` of the record `Core`. The core registers the bus (`AddBus`): `Pipelines` (one for the app), the scoped `IBus` and the scoped `ScopeContext`. The bus reads `AppTypes` from the services to find the behaviours. All these projects target `netstandard2.0`, for Unity and for the compiler.

The tests of the bus are in `tests/Bus.Tests` (`docs/test-projects.md`).
