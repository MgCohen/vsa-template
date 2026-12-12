# The handler pipeline

Each message (a command, a request or an event) goes through the bus to its handlers. App code has one way in: `IBus.Publish(message)`. The bus finds the pipelines of the type of the message, and each pipeline decides how many handlers it runs, what runs before and after them, and whether the run goes on to the next pipeline. An app that defines nothing gets the default pipelines: they run each message at once, with no steps.

## The bus

```csharp
public interface IBus {
    Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);
    IDisposable Subscribe<THandler>() where THandler : class;
    IDisposable Subscribe(object handler);
}
```

| Type | Project | Use |
|---|---|---|
| `IMessage<TResponse>` | Umpire.Messages.Contracts | Each message. `TResponse` is the value of `Publish` |
| `IEvent` | Umpire.Messages.Contracts | `IMessage<Unit>`: a message with no value |
| `IRequest<TResponse>`, `IResponse` | Umpire.Messages.Contracts | The core request: one handler, one response. `TResponse` is an `IResponse` |
| `ICommand`, `ICommand<TResult>` | Umpire.Vsa (`Commands/`) | The VSA command. `ICommand` is the marker of each command, and `ICommand<TResult>` derives from it and from `IMessage<T>` |
| `IntegrationEvent` | Umpire.Vsa (`Events/`) | The VSA event: an abstract record that is an `IEvent` |

There is no message type without a response type: a message with nothing to give returns `Unit`. A base of messages is generic too, for example `JobRequest<TReport> : IRequest<TReport>`.

| Rule | Detail |
|---|---|
| One bus for each scope | `IBus` is scoped. A publish runs in the scope of its bus, and each handler, step and hook comes from that scope. Inject `IBus` in a handler, a presenter or a view |
| The root bus | One singleton of the core (`RootBus`, internal), not the scoped `IBus`. A subscription on it is app-wide. The type scan uses it. It works also when the provider validates scopes (`ValidateScopes`, the default of ASP.NET Core in Development) |
| Hosts | A host reads its input with the serializer (`ISerializer`), and sends the message by its type (`Bus.PublishObject`). That untyped way in is internal to the hosts |
| Blocking | `Publish` returns a task. Do not block on it (`.Result`, `.Wait()`) on the thread of a client, for example a Blazor circuit or the Unity main thread |

### Subscriptions

The type scan subscribes each handler class of the app at start: each concrete class that implements `IHandler<TMessage, TResponse>`, directly or through a handler base. That is the same as `Subscribe` on the root bus, done for you. Resolve `IBus` only in a scope: with `ValidateScopes`, `IBus` from the root provider fails.

| Call | Effect |
|---|---|
| `bus.Subscribe<THandler>()` | `THandler` handles the publishes of this bus. Each publish resolves it in its own scope |
| `bus.Subscribe(handler)` | This instance handles the publishes of this bus |
| `subscription.Dispose()` | The subscription ends |

A subscription belongs to the bus that made it. On the root bus it gets the publishes of each scope. On the bus of a scope it gets only the publishes of that scope, and it ends with the scope. A type that is not a handler, an abstract type or an open generic type fails.

### The context of a scope

Each scope has a `ScopeContext` with an optional `SynchronizationContext`. When it has one and a publish starts on another thread, the bus posts the whole publish to that context, and the task of `Publish` completes when the run ends. Thus a publish from a timer, a background loop or a library that uses `ConfigureAwait(false)` runs on the thread of its client.

| Host | Context of a scope |
|---|---|
| `WebHost` with views | The context of the Blazor circuit, set when the circuit opens |
| vsa-unity | The main thread |
| `/api`, the console, a plain test | None: a publish runs where it starts |

An app or a test can set or replace it: `scope.ServiceProvider.GetRequiredService<ScopeContext>().Context = context`.

## The chain of pipelines

A message joins each pipeline whose type it has: each class, interface and open generic base on its type graph. The pipelines run most specific first, then the default pipeline of the core at the root.

```text
NoteCreated : IntegrationEvent          the IntegrationEvent pipeline ─▶ default
CreateNoteRequest : IRequest<R>         the IRequest<> pipeline (ends the run)
StrikeCommand : ArenaCommand<int>       the ArenaCommand<> pipeline (ends the run)
Tick : IEvent, with no pipeline of its kind     default only
```

| Rule | Detail |
|---|---|
| Order | A pipeline of a narrower type runs before a pipeline of a wider type. Unrelated pipelines (siblings) run in the order of the full names of their types. That order is not part of the contract |
| Once | Each pipeline runs at most one time in a publish. A base that two branches reach runs one time |
| Ends the run | A pipeline with `.EndsRun()`, a rejection and a fault stop only their own branch. A wider pipeline runs if at least one branch that reaches it went on |
| Default | The core adds the default pipeline on `IMessage<>`. It takes the handlers that no other pipeline takes, runs them, and ends the run. With no handler, it does not run |
| Two pipelines on one type | A type can have more than one pipeline if their handler bases differ, for example the event pipeline and the presenter pipeline on `IntegrationEvent`. They run in the order of `AddPipeline`, and each one runs only if the one before it went on. The steps of `AddPipelineStep`, the default validators and the hooks run only in the first pipeline of the type, so they run one time for each publish. A second `AddPipeline` for the same type fails if one of the two has no handler base or both share a handler base. A handler that two pipelines of one type take stops the start: exclude it from one with `.Except(typeof(TBase))` |
| The result | The first error of the run (a rejection, or an error result of a handler). Else the value of the first pipeline with one handler that ran a handler. Else `Unit`. A message with a value that no pipeline with one handler ran gives the error `message.no_value` |

### Which pipeline takes a handler

A handler of a message type `M` joins the nearest pipelines whose type `M` has, if the pipeline takes it (`HandlersOf`, a filter by handler base or interface). If no pipeline takes it, it joins the default pipeline. Each handler instance runs at most one time in a publish: the first pipeline that reaches it runs it.

A pipeline with `.SingleHandler()` runs one handler: the handler of the nearest type wins. If that pipeline has no handler for the message and another pipeline with one handler of the chain has one, the pipeline passes the message on. If no pipeline with one handler has a handler, the nearest one runs its stages and gives the error `message.no_handler`.

### Start checks

The start checks each message and handler of the modules (the namespaces of the module classes).

| Check | Default | Key in `.umpireconfig` |
|---|---|---|
| Two handlers of the same message type in a pipeline with one handler | Error, the start stops | none |
| A handler of a message with a value, and no pipeline with one handler on its type | Error, the start stops | none |
| A message with no handler in its pipeline with one handler | Warning | `umpire.messages.no_handler` |
| A message whose handlers run only in the default pipeline | Info | `umpire.messages.only_default` |

A level is `off`, `info`, `warning` or `error`, for example:

```toml
[umpire.messages]
no_handler = "error"
```

Two handlers at the same distance through two base types or two interfaces are found at the publish, with an error that names both.

## One run

```text
Publish ──▶ for each pipeline of the chain: Envelope (id, parent, depth) ──▶ Runner: run now, or keep the envelope
                                                 │
   early steps ─▶ Validate ─▶ before steps ─▶ Before hooks ─▶ Handle ─▶ After hooks ─▶ after steps ─▶ Outcome
                                                 │
Publish ◀── Result<T> (the value or the Error, with its envelope)
```

| Stage | Who gives it | Rule |
|---|---|---|
| Early steps | `.BeforeStep<T>(priority)` with a priority below 0 | Lowest priority first, then the order of the builder. Same rules as a before step |
| Validate | Each validator of the validator bases of the pipeline (default `Validator<TMessage>`) | It checks the message as it is at this stage. The first `Error` rejects the message: the handler does not run |
| Before steps | `.BeforeStep<T>()` in the builder of the pipeline, priority 0 or more | Lowest priority first, then the order of the builder. It returns the message: the same one, or a copy made with `with` |
| Before hooks | Each Before hook for the message type, if no earlier pipeline of the publish ran it | By full type name. It returns the message, or rejects it with `envelope.Reject(error)` |
| Handle | The handlers that the pipeline takes | One handler with `.SingleHandler()`, else zero or more. If one of many handlers throws, its error goes in the result, and the next handler runs. A cancellation stops the run |
| After hooks | Each After hook for the message type, if no earlier pipeline of the publish ran it | By full type name. Each outcome, also a fault |
| After steps | `.AfterStep<T>(priority)` in the builder | Highest priority first, then the order of the builder. Each outcome, also a fault |

Validation has the priority 0 (`Pipeline.ValidationPriority`). The default priority of a step is 0, so a step runs after validation unless its priority is lower. The validators run by full type name. A validator, a hook or a typed step for a message type also applies to each type that derives from it. `AfterHook<ArenaCommand<int>, int>` sees each move, and `AfterHook<StrikeCommand, int>` sees only strikes.

## Each after call runs

The After hooks and the after steps run in each run: after an accept, a reject and a fault. Each one runs also when an earlier After hook or after step throws. The first exception of the run faults the envelope and goes to the caller. The later exceptions do not.

## A step that holds a lock

A lock or a serial queue for each match scope is a pair of steps with the same low priority. The before step takes the lock before validation. The after step with the same priority runs after the other after steps, and it releases the lock.

```csharp
.BeforeStep<EnterLock>(-10)
.AfterStep<ExitLock>(-10)
```

```text
EnterLock ─▶ Validate ─▶ before steps ─▶ Before hooks ─▶ Handle ─▶ After hooks ─▶ after steps ─▶ ExitLock
```

```csharp
public sealed class EnterLock : BeforeStep {
    public override async Task<object> BeforeAsync(Envelope envelope) {
        await envelope.Services.GetRequiredService<MatchQueue>().EnterAsync();
        envelope.Items["match.lock"] = true;
        return envelope.Message;
    }
}

public sealed class ExitLock : AfterStep {
    public override Task AfterAsync(Envelope envelope) {
        if (envelope.Items.Remove("match.lock")) {
            envelope.Services.GetRequiredService<MatchQueue>().Exit();
        }
        return Task.CompletedTask;
    }
}
```

- The after step runs also when an early step threw before the lock, so it releases only a lock that the run holds (`envelope.Items`).
- A send from a handler inside the lock runs the same steps. If it goes to the same queue, the step must let the child run, for example with `envelope.Parent`.
- The pipeline gets each step from `envelope.Services` (`ActivatorUtilities.GetServiceOrCreateInstance`). Register the step type with a factory or an instance to give its values.

## Validator bases

Each pipeline runs the validators of its validator bases. With no `ValidatorsOf`, the base is `Validator<>`. A validator for an interface or a base type of the message also runs, for example `Validator<IScoreEvent>`.

| Pipeline | Validator base |
|---|---|
| Commands, events, requests, presenters, a module pipeline | `Validator<>` |
| A module pipeline with `.ValidatorsOf(typeof(MyCheck<>))` | `MyCheck<>` only |

If a type has two pipelines, the default validators (`Validator<>`) run only in the first one. A later pipeline of that type runs validators only if it names its validator bases with `ValidatorsOf`.

A validator base is an open generic type with one type parameter, the message, and it implements `IValidation`. Give it `[AutoRegister]`, so the scan finds its validators.

## Hub steps: each message of the app

The hub is the central point of the messages. Each publish of a bus goes through it before it goes to the chain of its message, also a publish from inside a handler. A pipeline that a caller builds and calls directly (`PipelineBuilder.Build`, then `Pipeline.SendAsync`, for example in the unit test of one command handler) does not run the hub steps. A hub step runs one time for each publish, whatever pipelines run it. A pipeline step runs only in its own pipeline.

```text
Publish ──▶ hub steps (before, in registration order) ──▶ the chain of the message ──▶ hub steps (after, in reverse order)
```

```csharp
sealed class MaintenanceStep(MaintenanceMode mode) : HubStep {
    public override Task<Error?> BeforeAsync(object message, IServiceProvider services, CancellationToken ct) =>
        Task.FromResult(mode.IsOn ? new Error("app.maintenance", "The app is in maintenance.") : null);
}

services.AddHubStep<MaintenanceStep>();
```

| Rule | Detail |
|---|---|
| Who adds one | Only the kernel and plugin modules. A feature module adds steps to its own pipeline. The rule `Feature` has at most 0 types of `HubStep` states it. No check examines it |
| Order | `AddHubStep<T>(priority)`: the lowest priority first, then the order of registration. Each step is added one time |
| Before | It returns `null` to go on, or an `Error`: then the message does not run, the sender gets the error, and the later hub steps do not run |
| After | It runs for each hub step whose before part ran, in reverse order, also after a reject or a throw. The result is `null` after a throw. A throw in one after part does not stop the others: the first exception goes to the sender |
| Cancellation | Each part gets the token of the send. The hub does not stop a cancelled send by itself: the pipeline and its runner decide, as before |
| A chain | The hub steps run one time for each publish, also when more than one pipeline runs the message |
| Services | The step comes from the scope of the bus, so it can use scoped services |

## Steps and hooks

A step belongs to one pipeline: the builder names it. `services.AddPipelineStep<TStep>(priority)` adds one step to each pipeline of the app, the default pipeline too; a typed step (`BeforeStep<T>`) still runs only for messages of `T`. The step runs one time in each pipeline of the chain. The unit test base records each event with a hub step (one time for each publish), and it uses `AddPipelineStep` to stop the event handlers (`docs/architecture-rules.md`). A hook belongs to a module: the pipeline finds it by its message type, as it finds a validator. A hook works for each message kind: a request, a command and an event. The name of a hook ends with `Hook`, so that a reader knows that it runs before or after the handlers of each message of its type.

A before step, a validator or a Before hook can reject the message (`envelope.Reject(error)`) or end the run of its pipeline with no handler (`envelope.EndRun()`). After `EndRun`, the envelope is accepted with `Unit`, and its branch of the chain ends. A message with a value (for example a request) that ends in a pipeline with one handler gives the error `message.no_value`: to stop it, use `Reject(error)`.

| Base | Project | Sees |
|---|---|---|
| `BeforeStep`, `AfterStep` | Umpire.Messages.Handlers | Each message of the pipeline, as `Envelope`. The step casts |
| `BeforeStep<T>`, `AfterStep<T>` | Umpire.Messages.Handlers | Each `T` of the pipeline, as `IEnvelope<T>` |
| `BeforeHook<TMessage>` | Umpire.Messages.Handlers | The message. It returns the message, or rejects it |
| `AfterHook<TMessage>` | Umpire.Messages.Handlers | The message and its outcome, `IMessageResult` |
| `AfterHook<TMessage, TResponse>` | Umpire.Messages.Handlers | The message and its outcome, `Result<TResponse>` |

```csharp
sealed class ArmorHook : BeforeHook<StrikeCommand> {
    public override Task<StrikeCommand> BeforeAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult(envelope.Message with { Damage = Math.Max(0, envelope.Message.Damage - 1) });
}
```

- Put each hook in its own slice, in a module of the app. Its name ends with `Hook`.
- A hook binds to the one part `Hooks` of the definition, for each message kind.
- A hook runs for each message that fits its type argument. `AfterHook<ICommand>` runs for each command, and `AfterHook<StrikeCommand>` only for strikes.
- Module code uses only the hook bases. `IBeforeCall` and `IAfterCall` are public for the hook bases.
- Two hooks have no order between them, except the type name. If the order is important, write one hook that does both parts.

### When a hook runs

| Rule | Detail |
|---|---|
| Selection | A pipeline selects a hook by its message type, as it selects a validator. A pipeline names no hook base |
| One run for each publish | A hook runs one time in a publish, in the first pipeline of the chain that runs it: the most specific pipeline. A later pipeline of the chain does not run it again |
| Two pipelines on one type | Only the first pipeline of the type, in the order of `AddPipeline`, runs the hooks. If that pipeline has `AcrossScopes()`, its hooks run one more time in each joined scope |
| The default pipeline | It runs no hook. A message that only the default pipeline runs gets no hook, also from a hook of `object` |
| The scan | The scan selects a hook by assembly, not by module. A hook of `ICommand` in a scanned assembly runs for each command of each app that scans that assembly |
| The unit test base | `VsaUnitTest.Send` runs only the handler of the command, and no hook |

A chain of two pipelines with different message types (for example a module pipeline of `Hopped` and a pipeline of its base `Moved`) has two known limits:

- A before hook runs only in the most specific pipeline. Each pipeline of the chain makes its envelope from the published message, so a handler of the wider pipeline gets the message without the change of the hook.
- An after hook runs after the most specific pipeline, and before the handlers of the wider pipeline. It gets the outcome of the most specific pipeline only, also when a handler of the wider pipeline fails.

The bus reads `Scope` and `Priority` of a validator or a hook one time for each pipeline and message type, from the first instance, and keeps the values. So each behaviour gives a constant value for both: a value that changes with the message or with a service is not read again.

## Envelope and result

The envelope is what is sent. The pipeline makes it, and each stage of the run gets it. The result is what comes back. The handler makes it, and the pipeline adds the envelope.

| Type | Project | Members |
|---|---|---|
| `Envelope`, `Envelope<TMessage>` | Umpire.Messages.Contracts | `Id`, `Parent` and `Depth` (the call chain), `State`, `Stage`, `Cancellation`, `Services`, `Items`, `Error`, `Result`, `Message`, `Original` |
| `Result<T>` | Umpire.Messages.Contracts | `IsSuccess`, `Value`, `Error`, `Envelope`. It converts from a `T` and from an `Error` |
| `Unit` | Umpire.Messages.Contracts | The value of a message with no value, for example an event |

| State | When |
|---|---|
| `Listed` | The runner keeps the envelope. It has not run yet |
| `Running` | The run started |
| `Accepted` | The handler ran. Its result can still have an `Error` |
| `Rejected` | A validator, a before step or a Before hook rejected the message. The handler did not run |
| `Faulted` | An exception. The After hooks and the after steps run, then the exception goes to the caller |

Each envelope gets the next `Id` of one counter of the process. A send in a handler, a hook or a step gets the running envelope as its `Parent`, also when it goes to another pipeline. Domain code does not see results or envelopes.

## Handlers

Each handler takes the envelope and returns `Result<T>`:

```csharp
sealed class StrikeHandler(ArenaLog log) : CommandHandler<StrikeCommand, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult<Result<int>>(envelope.Message.Damage);
}

sealed class RangHandler(RingLog log) : IntegrationEventHandler<Rang> {
    public override Task<Result<Unit>> HandleAsync(IEnvelope<Rang> envelope) {
        log.Add(envelope.Message.Bell);
        return Done;
    }
}
```

### How the pipeline calls a handler

Each handler implements `IHandler<TMessage, TResponse>` (Umpire.Messages.Contracts), directly or through a handler base. The pipeline finds the handlers by it, and calls its `HandleAsync`.

```csharp
public interface IHandler<in TMessage, TResponse> : IHandler<TMessage> where TMessage : class, IMessage<TResponse> {
    Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
```

| Handler kind | Contract |
|---|---|
| `CommandHandler<TCommand, TResult>` | `IHandler<TCommand, TResult>` |
| `RequestHandler<TRequest, TResponse>` | `IHandler<TRequest, TResponse>` |
| `IIntegrationEventHandler<TEvent>` | `IHandler<TEvent, Unit>` |

- For each handler of a route, the pipeline closes one internal call over the message type of the handler and its response type, one time. The message type is the type argument of the handler contract, not the run-time type of the message.
- A pipeline needs no call line for a handler kind.
- `IHandler<TMessage>` is a marker with no members. A class that implements only the marker is not a handler: the type scan, `.Handlers(...)` and `Subscribe` stop with an error that names the class and `IHandler<TMessage, TResponse>`.
- `.AfterHandled<THandler>(action)` runs the action on each handler instance of type `THandler` after its call returns a result, also an error result. A throw skips the action. The same action two times runs one time. `services.AddAfterHandled<THandler>(action)` adds it to each pipeline: the presenters raise `Changed` with it.
- `.HandlersOf(base)` is the filter of the pipeline: it takes only the handlers that derive from the base or implement the interface, for example `.HandlersOf(typeof(IIntegrationEventHandler<>))`.

The call casts the handler to the closed handler type of its message type. Thus one class can handle many message types, for example a presenter:

```csharp
public sealed class CardPresenter(IBus bus) : Presenter(bus),
    IIntegrationEventHandler<CardAdded>, IIntegrationEventHandler<CardRemoved> { ... }   // one HandleAsync for each event
```

### Which handler runs

A handler of a base message type also handles each derived message. The pipeline uses one match for all stages: a part for `B` applies to each message that is a `B` (`MessageTypes.Applies`).

| Pipeline | Handlers that run |
|---|---|
| `.SingleHandler()` (commands, requests) | The handler of the nearest type: the exact type first, then the nearest base type or interface. If two handlers have the same distance, the publish fails, and the error names both |
| Zero or more (events) | Each handler of the event type, of each base type and of each interface, one time each. The nearest type comes first. Types at the same distance run in the order of their full names |

Two handlers of the same message type stop the start. Two handlers at the same distance through different types are found at the first publish of that message type, because a derived message type can come from any module.

```csharp
public abstract record JsCommand<TResult> : ICommand<TResult> { ... }
public sealed record AskConfirm(string Text) : JsCommand<bool> { ... }
public sealed record CopyText(string Text) : JsCommand<Unit> { ... }

public sealed class JsCommandHandler<TResult>(IServiceProvider services) : CommandHandler<JsCommand<TResult>, TResult> {
    public override async Task<Result<TResult>> HandleAsync(IEnvelope<JsCommand<TResult>> envelope) { ... }
}
```

The message also closes an open handler. For `AskConfirm`, the pipeline reads `bool` from the base chain and closes `JsCommandHandler<bool>`, with a check of the constraints. Open validators and open hooks are closed the same way. The route of each message type is made one time. The open class can have more than one generic parameter, and its message type can nest them, for example `PutHandler<T> : CommandHandler<Put<T>, int>`. `OpenGenerics.Unify` solves the parameters and checks the constraints. If a type parameter of the handler is not in its message type, the start stops. An open handler in `Handlers(typeof(...))` gets the same check when its pipeline is made. A message can implement one generic interface two times, for example `IWrap<int>` and `IWrap<string>`. Then an open handler of `IWrap<T>` closes for each one: an event runs each closure, and a command fails with the error of two handlers at the same distance. If a sent message does not meet a constraint of the open handler, the error names the handler, the message and the constraint. In Unity (IL2CPP), the `[AutoClose]` types make the closed types exist at build time (`docs/composition.md`). The JS commands are in `docs/js-interop.md`.

## Runners

| Runner | Behavior |
|---|---|
| `InlineRunner` | The default. Each send runs at once. A send from a hook or a step runs inside the run of its parent |
| A custom `IRunner` | `RunAsync(envelope, run)` decides when `run` starts, for example in a `try` block that records a fault (the `OperationRunner` of the engine) |

The runner of each pipeline decides when its run starts. A publish inside a handler runs inside the run of its parent with `InlineRunner`: the inner publish ends before the outer handler goes on. A `Publish` task completes when its own message has run. Runners that keep a message in a queue or a stack until a later start (for example one time in each frame of a game loop) belong to the `vsa-unity` package.

## Define a pipeline

A pipeline names types: the message base, the handlers, the validator bases, the runner and the steps. It names no hook base. The one exception is the `AfterHandled` action, which is a delegate.

```csharp
public sealed class ArenaModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<ArenaLog>();
        services.AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>))
            .SingleHandler()
            .EndsRun()
            .BeforeStep<TagStep>()
            .AfterStep<AuditStep>());
    }
}
```

| Member | Use |
|---|---|
| `new PipelineBuilder<TMessage>()` | A pipeline for `TMessage` and each type that has it |
| `new PipelineBuilder(typeof(IRequest<>))` | The same for an open generic base, for example each request. A type that is not a message (`IMessage<T>` or an open generic type that derives from it) stops the start in `AddPipeline` |
| `.SingleHandler()` | One handler: the nearest one. Default: zero or more |
| `.EndsRun()` | The run does not go on to the wider pipelines. Default: it goes on |
| `.Except(typeof(TBase))` | The pipeline does not take a handler that derives from `TBase`. Default: it takes each handler of its handler bases |
| `.AcrossScopes()` | After the run in the scope of the publish, the router runs this pipeline in each other joined scope, on the context of that scope, with no wait (`docs/presenter-events.md`, "Scopes"). Default: off. Only the VSA presenter pipeline sets it. An event needs no mark: it goes to the other scopes if a pipeline with the setting has a handler for it |
| `.Handlers<TBase>()`, `.HandlersOf(typeof(TBase<,>))` | The filter: only the handlers that derive from the base or implement the interface. With no filter, the pipeline takes each handler of its message type |
| `.Handlers(typeof(A), typeof(B))` | Subscribes these handlers app-wide. On a pipeline that `Build` makes, only these handlers run |
| `.AfterHandled<THandler>(action)` | An action on each `THandler` instance after its call returns a result. Add each action one time |
| `.Runner<TRunner>()` | The runner. Default: `InlineRunner` |
| `.ValidatorsOf(typeof(A<>))` | The validator bases of this pipeline. Default: `Validator<>` |
| `.BeforeStep<T>(priority)`, `.AfterStep<T>(priority)` | A step of this pipeline. `T` derives from `BeforeStep` or `AfterStep`. Default priority 0. Add each step one time |
| `.Build(services)` | A new `Pipeline` with its own runner, out of the bus. `pipeline.SendAsync<TResult>(message)` runs a message of `TMessage` on it, and a message of another type fails. Use `.SingleHandler()` for a message with a value |
| `services.AddPipeline(builder)` | The pipeline of the bus for its type |
| `.StopOnThrow(ThrowStop)` | What a throw of a handler stops in this pipeline. Default: the setting of the bus |
| `.FromOriginal()` | The run gets the message as the caller published it, not the message that a before hook of an earlier pipeline replaced. Default: the current message |

### Bus settings

| Member | Use |
|---|---|
| `services.StopOnThrow(ThrowStop)` | The default throw setting of each pipeline. Default: `ThrowStop.Handler` |
| `services.AddDefaultPipeline(new PipelineBuilder<IMessage>()...)` | Replaces the default pipeline of the bus. Its type is `IMessage` |
| `services.WithoutDefaultPipeline()` | The bus has no default pipeline. A handler, a validator or a hook that no pipeline accepts stops the start, and the error text gives each fix |

| `ThrowStop` | A throw of a reaction | A throw of the responder |
|---|---|---|
| `Handler` | An error in the result. The next handler runs | Goes to the caller |
| `LocalRun` | Stops the run of this pipeline. The next pipelines run. The publish gives the error, unless a responder in another pipeline gives the value | Stops the run of this pipeline. The publish gives the error |
| `Publish` | Stops the publish and goes to the caller | The same |

A throw of an after hook faults the run in each setting.

Each kind adds its default pipeline with `AddPipeline`, as a module does:

| Pipeline | Type | Settings | Filter | Hooks |
|---|---|---|---|---|
| Default (core) | `IMessage<>` | Zero or more, ends the run | None | None |
| Requests (VSA) | `IRequest<>` | `.SingleHandler().EndsRun()` | None | Yes |
| Commands (VSA) | `ICommand<>` | `.SingleHandler().EndsRun()` | None | Yes |
| Events (VSA) | `IntegrationEvent` | Zero or more, goes on | `IIntegrationEventHandler<>`, except `Presenter` | Yes |
| Presenters (VSA) | `IntegrationEvent` | Zero or more, goes on, `.AcrossScopes()`. Runs after the events pipeline, if it went on | `Presenter` | None: the events pipeline is first |

A module pipeline on a narrower type runs before the default of its kind, for example `ArenaCommand<>` before `ICommand<>`. Give it `.EndsRun()` if the wider pipeline must not run after it.

## Projects

| Project | Types |
|---|---|
| Umpire.Messages.Contracts | `IMessage<T>`, `IEvent`, `IBus`, `IHandler<T>`, `IHandler<TMessage, TResponse>`, `IEnvelope`, `IEnvelope<T>`, `Envelope`, `EnvelopeState`, `EnvelopeStage`, `Result<T>`, `Error`, `Unit`, `IMessageResult` |
| Umpire.Kernels (`src/framework/Kernel/Messages/`, namespace Umpire.Messages.Handlers) | `PipelineBuilder`, `PipelineBuilder<T>`, `Pipeline`, `Pipelines` (the hub), `ScopeContext`, `MessageChecks`, `IRunner`, `InlineRunner`, `Validator<T>`, `IValidation`, `BeforeStep`, `AfterStep` and their typed forms, `BeforeHook<T>`, `AfterHook<T>`, `AfterHook<TMessage, TResponse>`, `IBeforeCall`, `IAfterCall`, `AddPipeline`, `AddPipelineStep`, `AddAfterHandled`, `AddHubStep`, `AddBus` |
| Umpire.Vsa (`Commands/`, `Requests/`, `Events/`) | The handler bases, the message bases (`ICommand`, `ICommand<T>`, `IntegrationEvent`), and the default pipeline of each kind |

The bus is in the kernel, in `src/framework/Kernel/Messages/`, with the folders `Bus/`, `Pipeline/`, `Hub/`, `Runners/`, `Stages/` and `Envelopes/`. The namespace of each file is `Umpire.Messages.Handlers`. In a definition, the bus is the part `KernelParts.Messages` of the record `Core`.

The core registers the bus (`AddBus`): `Pipelines` (one for the app: the pipelines, the subscriptions and the chain of each message type), the scoped `IBus` and the scoped `ScopeContext`. Each pipeline reads `AppTypes` from the services: it finds the validators of its validator bases and the hooks of its message type, and the hub finds the handlers. A pipeline built from services with no `AppTypes` takes only listed handlers, and `HandlersOf` fails. All these projects target `netstandard2.0`, for Unity and for the compiler.

Later: a publish that reaches the subscriptions of other scopes (layer 2), results of many handlers with a value, the override of the default pipeline, pipelines made of components (MgCohen/vsa-template#432), and the architecture checks of a handler with no publish and a publish with no handler.
