# Module layout

A feature module (`App/Features/<Feature>/`) keeps each slice in one flat folder, `Slices/<Slice>/`, with any file names. A plugin module (`App/Plugins/<Module>/`) has no slices: it has one folder for each layer, as the framework has (see [Plugin module layout](#plugin-module-layout)). The folders select the layers. The app has one root project, and the rule engine checks each use against the definition (see [Projects](#projects)).

## Layout

```
App/Features/Notebook/
├─ NotebookModule.cs, NotebookSettings.cs             module class and its settings
├─ Domain/  Infrastructure/  Presenters/
└─ Slices/
   ├─ CreateNote/       CreateNoteRequest.cs, CreateNoteResponse.cs, NoteCreated.cs, CreateNoteHandler.cs
   ├─ DeleteNote/       DeleteNoteRequest.cs, DeleteNoteResponse.cs, NoteDeleted.cs, DeleteNoteHandler.cs
   ├─ ListNotes/        ListNotesRequest.cs, ListNotesResponse.cs, NoteDto.cs, ListNotesHandler.cs
   └─ LogNoteCreated/   NoteCreatedHandler.cs
```

A module with commands and a published domain (the modules `Battle`, `Cards` and `Resources` in `tests/Fixtures/Modules/App/Features/`):

```
App/Features/Cards/
├─ CardsModule.cs                                     module class
├─ Domain/Shared/       Cost.cs
├─ Presenters/          CostLabel.cs
└─ Slices/
   └─ PayCost/          PayCostCommand.cs, PayCostResult.cs, CostPaid.cs, PayCostHandler.cs
```

- Organize the code by slice, not by layer. Each slice is one folder, `Slices/<Slice>/`, with its request, response, events, handler and helpers.
- A slice uses only its own types and `Slices/Shared/`.
- Keep shared code small. Move code to a shared location only when two or more slices need it.
- A module has only the layer folders that it needs. Ping has only `Slices/`.
- All files of one slice have one namespace, for example `Notes.Features.Notebook.Slices.CreateNote`. Each namespace starts with the app name (the name of the root project in the block folder) and follows the folders under `App/`. This is a guideline: no check reads the namespace.
- An event is in the slice that publishes it. A slice has one kind of handler: a request handler, an event handler or a command handler.
- `Slices/Shared/` holds contracts that more than one slice uses. It is the part `Slice.Shared`, not a slice: the slices and the presenters of its own feature use it, and the slice counts do not count it.

## Plugin module layout

A plugin module is the base of the same layer in each module, as the VSA pack (`src/packs/Vsa`) is. It has the layout of the framework: one folder for each message kind (`Requests/`, `Events/`, `Commands/`), one folder for each other layer, and no `Slices/`. Its module class inherits `Module` or `Module<TSettings>`, as the module class of a feature module does. The folder `Plugins/` makes it a plugin module. `umpire add plugin <Name>` writes a new one.

```
App/Plugins/Pipeline/
├─ PipelinePlugin.cs                                  module class: PipelinePlugin : Module
├─ Requests/           Message.cs                     abstract record Message, MessageId : IResponse
│                       MessageHandler.cs              abstract MessageHandler<T> : RequestHandler<T, MessageId>
├─ Events/              MessageHandled.cs
│  └─ Audit/            MessageAudit.cs, AuditConfig.cs
└─ Commands/            Step.cs                        abstract record Step<T> : ICommand<T>
   └─ Steps/            StepHandler.cs                 abstract StepHandler<TStep, TResult> : CommandHandler<TStep, TResult>
```

The kernel (`src/packs/Vsa/Kernel/`) has the same kind folders: `Requests/`, `Events/` and `Commands/`, with the namespaces `Umpire.Vsa.Requests`, `Umpire.Vsa.Events` and `Umpire.Vsa.Commands`. Each kind folder holds the contract base and the handler bases of its kind.

In the definition, the kind folder of a plugin module is the part of its kind, for example `Commands`. Each type in it binds by its base type to a role part: `Commands.Contracts` or `Commands.Handlers`. A slice has the same role parts in its folder. A hook binds to the part `Hooks`, which has no message kind: its own folder `Hooks/` in a plugin module, the slice folder in a slice. In the kernel, each kind folder is one part with no role parts.

The other layers (`Domain/`, `Domain/Shared/`, `Infrastructure/`, `Presenters/`) have the same folders as in a module. A module slice derives from a plugin base, for example `Heal : Step<HealResult>` and `HealHandler : StepHandler<Heal, HealResult>`.

## Packs of an app

An app can have its own packs in `App/Packs/<Name>/`. Each one is an inner block: the architecture in its `Definition/` folder is its check entry, and `PackDefinition` checks its shape. The app sees each pack as the one part `Pack`. A pack variant there adds module kinds with their own group folders, for example `App/EcsFeatures/<Module>/`. See `pack-variants.md`.

```
Shop/
├─ Views/
└─ App/
   ├─ Host/  Features/  Plugins/
   ├─ EcsFeatures/Combat/   a module of the kind EcsFeature
   └─ Packs/Ecs/            Definition/, Kernel/
```

## Projects

A VSA app has three roots in its block folder:

| Root | Folder | Contains |
|---|---|---|
| `App` | `App/` | `<Name>App.cs`, `Program.cs`, `Host/` (custom host code only), `Features/`, `Plugins/`, `Packs/`, `Tests/` |
| `Definition` | `Definition/` | Optional: the definition project with the definition class, its records and externals, optional `Tests/` |
| `Views` | `Views/` | The views of a web app |

The project files and `.umpireconfig` stay at the top of the block folder. A pack has the same `Definition/` root, for example `src/packs/Vsa/Definition/Umpire.Vsa.Definition.csproj`.

An app has one root project in the block folder. It compiles each file in its folder tree, so a module, a slice or a plugin needs no project of its own. All other projects are optional, for example a test project or a separate assembly.

```
tests/Fixtures/Notes/
├─ Notes.csproj                 root project: App/, Views/
├─ App/
│  ├─ NotesApp.cs  Program.cs
│  ├─ Features/Notebook/  Features/Ping/
│  └─ Tests/Notes.Tests.csproj  nested project: the root project does not compile App/Tests/
└─ Views/
```

| Rule of the package `Umpire` | Effect |
|---|---|
| Nested project | The parent project does not compile its folder |
| `bin/`, `obj/` | Not source folders, at each depth |
| `UmpireExcludedFolders` | Not source folders. Compile scope only: the definition and the engine do not read it. Default: `node_modules` |
| Framework references | Each project gets the base of each layer |

A web root project uses the .NET web SDK and references the web host and the views (`Umpire.Web`) and the rule engine (`Umpire.Engine`):

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Umpire.Web" Version="0.2.0" />
    <PackageReference Include="Umpire.Engine" Version="0.2.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

Each `Umpire.*` package, for example `Umpire.Console`, gives its version: `Version`, or a `PackageVersion` with central package management. Give each Umpire package the same version: the rule engine checks it (`UMP030401`). The references do not enforce the layers: the rule engine checks each use after the build (see `architecture-engine.md`).

A module in its own assembly (for example the fixture modules in `tests/Fixtures/Modules/`) has its own project in the module folder. It then references the other modules that it uses.

The host finds each class that inherits `Module` in the loaded assemblies. The name of a module is the last part of the namespace of its module class, for example `Notebook`. One assembly can have many modules.

`IResponse` is a marker interface. `IRequest<TResponse>`, `RequestHandler` and `VsaUnitTest.Handle` require it on the response, so the compiler rejects a response without it.

## The published domain (Domain/Shared/)

`Domain/Shared/` is the published domain of a module. It is a part of its own (`Domain.Shared`), and `Domain` leaves it out. Other modules use these types in their commands, events and handlers.

```csharp
// App/Features/Resources/Domain/Shared/ResourceKey.cs
public sealed record ResourceKey(string Name);

// App/Features/Cards/Domain/Shared/Cost.cs: no type of another module
public sealed record Cost(string Resource, int Amount);
```

- Put keys, ids and data records here. Put the rules in `Domain/`, for example `Resources/Domain/Wallet.cs`.
- A `Domain.Shared` type uses only its own module. The published domain of one module does not depend on another module.
- A type holds only immutable data. The rule engine checks that it is immutable (`UMP020303`).

## Plugins and the two meanings of Shared

| Name | What it is | Who uses it | List |
|---|---|---|---|
| `App/Plugins/` | Plugin modules: the base of each layer | The same layer of each module | The definition (`VsaDefinition`) |
| `Slices/Shared/` | Contracts that more than one slice uses | The slices of one module | None |
| `Domain/Shared/` | The published domain of one module | Other modules (table above) | None |

"Shared" is the name of two things in one module: `Slices/Shared/` and `Domain/Shared/`. A base of the whole app is a plugin module, not a Shared one.

The namespace of the published domain is `<App>.Features.<Module>.Domain.Shared`. `Shared` is a VB keyword. The `.editorconfig` of this repository turns off CA1716, because the code is C# only. A consumer app with CA1716 on turns it off in its own `.editorconfig`.

## Commands

A command goes from one module to another in the same process. It has one handler and one result.

| Message | Sent by | Handlers | Result | Transport |
|---|---|---|---|---|
| Request (`IRequest<T>`) | A client or a module | One `RequestHandler` | `IResponse` | In process (`IBus.Publish`), or HTTP on the web host |
| Command (`ICommand<T>`) | A handler of a module | One `CommandHandler` | Any type of the slice | In process, `IBus.Publish` |
| Event (`IntegrationEvent`) | A handler, after a change | Zero or more | `Unit` | `IBus.Publish` |

Each handler takes the envelope of its message and returns `Result<T>`, and each send returns `Result<T>`. A slice can also have validators for its messages: each `Validator<T>` is the part `Slice.Validators`, in the slice folder. A type in a slice that no type uses, for example a subclass that code finds by reflection, follows its base class in the same folder. A Before or After hook is in its own slice: it is the part `Hooks`, and a slice has one kind of handler. See `docs/handler-pipeline.md`.

A request and a command are messages (`IMessage`). An event is not a message. Name the types `<Name>Command`, `<Name>Result` and `<Name>Handler`:

```csharp
// App/Features/Resources/Slices/ChangeResource/
public sealed record ChangeResourceCommand(ResourceKey Resource, int Delta) : ICommand<ChangeResourceResult>;
public sealed record ChangeResourceResult(bool Changed, int Value);

sealed class ChangeResourceHandler(Wallet wallet) : CommandHandler<ChangeResourceCommand, ChangeResourceResult> {
    public override Task<Result<ChangeResourceResult>> HandleAsync(IEnvelope<ChangeResourceCommand> envelope) {
        var changed = wallet.TryChange(envelope.Message.Resource, envelope.Message.Delta, out var value);
        return Task.FromResult<Result<ChangeResourceResult>>(new ChangeResourceResult(changed, value));
    }
}
```

To send a command or publish an event, get `IBus` from the services and call `Publish`:

```csharp
// App/Features/Cards/Slices/PayCost/PayCostHandler.cs
sealed class PayCostHandler(IBus bus) : CommandHandler<PayCostCommand, PayCostResult> {
    public override async Task<Result<PayCostResult>> HandleAsync(IEnvelope<PayCostCommand> envelope) {
        var cost = envelope.Message.Cost;
        var changed = await bus.Publish(new ChangeResourceCommand(cost.Resource, -cost.Amount), envelope.Cancellation);
        if (!changed.IsSuccess) {
            return changed.Error!;
        }
        ...
    }
}
```

- The definition lets each handler use the `Commands.Contracts` of each module, so each handler can send each command.
- A command has exactly one handler. If two handlers handle one command, the start stops. If a command has no handler, the start logs a warning, and `Publish` gives the error `message.no_handler`.
- `AddCommandHandlers` (`Umpire.Vsa`, `Commands/`) adds the pipeline of `ICommand<>`, with one handler. The type scan subscribes each command handler of the modules (`docs/handler-pipeline.md`).
- A unit test sends a command to its handler with `VsaUnitTest.Send` (see `architecture-rules.md`).

VSA has no direction check for commands. See L-04 in "Open questions".

## Open questions

- Events that more than one slice publishes: put them in `Slices/Shared/`?
- L-04: which direction can commands go between modules? No check stops two modules that send commands to each other.
