# Vocabulary

Each term has one meaning in the code, the docs and the messages. Umpire is the product, and VSA is one architecture pack of Umpire. The section "Renames in step 8" gives the target name of each type that does not obey this page yet.

To make a first app and fix a first rule error, see [getting-started.md](getting-started.md).

## Naming rules

| Case | Rule | Example |
|---|---|---|
| One concept in many forms | Same word in each form | `Definition`: C# class, definition data, record, folder |
| One concept, a subtype | Base word plus a prefix | `Rule`, `LocalRule`, `BlockRule` |
| Same concept, same fields, two types | Merge them, or give a reason to keep both | The two `FolderAlias` records |
| Two unrelated meanings of one word | One meaning keeps the word. The other gets a different word | Check job and check helpers |
| Two types with one name | Rename one side. Do not use `global::` | `CheckModel.Binder` and `Umpire.Binding.Binder` |
| A general English word | No entry here. Write the full name of the thing | source, entry, root, hook, step |
| A standard word (SARIF, Roslyn, .NET, MSBuild) | Use the standard word | `Finding`, `BuildProperties`, `Validator` |

## Core words

| Term | Meaning | Code names |
|---|---|---|
| Rule | The whole concept: the definition statement, the code that enforces it, and its UMP code. A rule gives findings | `rules.For<A>().Uses<B>()`, `LocalRule`, `BlockRule` |
| Validator | A check of the input of one message, before its handler runs. It makes sure that the system is ready for the rules. A validator gives notices | `Validator<TMessage>` |
| Finding | One result of a rule: code, severity, message, file and line | `Finding` |
| Notice | One result of a validator (input notice), or of a step that fails (run notice) | `FindingKind.Input`, `FindingKind.Run` |
| Evaluation | One run of the validators and the rules on one block | `EvaluationJob` |
| Config | Any data model that configures a system. A `.umpireconfig` file is one config | `UmpireConfig`, `CheckConfig`, `ConfigKeys` |
| Kernel | The core project of an architecture: its folder, record, concept and install point. Also the project `Umpire.Kernels` | `Kernel`, `VsaKernel`, `Umpire.Kernels` |
| Definition | The architecture of a block, in each form: C# class, definition data, record, folder and project | `Definition`, `DefinitionData`, the root record `Definition` |
| Operation | An outside input in one shape: a name and a JSON object. It knows no host and no command type. The core converts each operation into a command | `Operation(string Name, JsonObject Values)` |
| Command | A message from outside the app to its inside. A host sends it, typed or from an operation. It has one handler and one response | `ICommand<T>` |
| Request | A VSA message from one module to another, with one handler and a response. No host sends it | `IRequest<T>` |
| Message | The base of all bus messages: commands, requests and events | `IMessage<TResponse>` |
| Response | The type that a command or a request returns. Architecture rules can limit which types implement it | `IResponse` |

### Rule kinds

The kind of a rule comes from its scope: what the rule can read. The topic of the rule does not set its kind.

| Kind | Reads | Does not read | Runs |
|---|---|---|---|
| Local rule | One file or one type, with the compiler data of that type | Folders, parts, definition, other types | In the analyzer, in each compile |
| Block rule | The whole block: all types, parts, the definition and the facts | None | In the engine, in the evaluation of a block |

If one type with its compiler data is enough to check a rule, it is a local rule. If the rule must know the part of a type, or must compare two types, it is a block rule. A usage rule (`Uses`, `Denies`) is a block rule.

### Producers and results

| Producer | Result | SARIF place | `FindingKind` |
|---|---|---|---|
| Rule | Finding | `results` | `Rule` |
| Validator of a step | Input notice | `toolConfigurationNotifications` | `Input` |
| A step that fails | Run notice | `toolExecutionNotifications` | `Run` |

Each UMP code has one descriptor: the SARIF `reportingDescriptor` and the Roslyn `DiagnosticDescriptor`. One rule or one validator has one code.

```
EvaluationJob (one block)
 ├─ Validator<EvaluationJobCommand>          job scope
 └─ job steps: find blocks, versions, load app, export, evaluate block
      ├─ Validator<StepCommand>                step scope: input notices
      ├─ the step; a failure gives a run notice
      └─ evaluate block: validators, then the block rules: findings
```

### Severity and mode

| Term | Values | Meaning |
|---|---|---|
| Severity | `Error`, `Warning`, `Info`, `Hidden` | How loud one finding or notice is. The names are the Roslyn `DiagnosticSeverity` names |
| Check mode | `Error`, `Warn` | Whether the findings of an evaluation fail the build. Config key `umpire.check.mode` |

## Kind words: Config, Settings, Options

| Word | Use |
|---|---|
| Config | All config data, from each source: file, code or MSBuild |
| Option | One key and its value, or one inner part of a config: `PartOptions`, `RuleOption` |
| Settings | Not used. Write "config" |

## New objects of steps 1 to 7

Each creator PR uses these names.

| Object | Names | PR |
|---|---|---|
| File library | Library `Umpire.IO`: `PathText`, `FolderWalk`, `IgnoredFolders`, `SafeFile`, `JsonFile`, `FileHash` | 2.1 to 2.7 |
| Process runner | `ProcessRunner`, `ProcessResult`, `ProcessArguments`, on `System.Diagnostics.Process` | 2.10 |
| Build log | `BuildLog` | 2.x |
| Key table | `ConfigKeys`, with one `ConfigKey` row | 3.x |
| Typed config read | `CheckConfig`. The reader of the check mode merges into it | 3.x |
| Finding record | `Finding`. `CodeFinding` merges into it | 4.x |
| Findings file | `SarifLog`: our subset of SARIF 2.1.0, with the SARIF names. No Sarif.Sdk, because the analyzer loads the engine | 4.x |
| Facts library | `FactsFile`, `FactsRows`, `FactsWriter`. `IFactSource` stays | 6.3 |
| Facts reader | Open: PR 6.3 decides. Proposal: `DllReader`, because the reader reads only DLL metadata and the deps file | 6.3 |
| Block steps | `BlockSteps`: the job steps that all evaluations of one block share | 6.1 |
| Step order | A property `Order` on each job step | OP.2 |
| Part chain | `IPartChain`. `PartGroup` is internal | 7.x |

## Product and packs

| Term | Meaning | Code names |
|---|---|---|
| Umpire | The product: framework, rule engine and tool | `Umpire.Kernels`, `umpire` tool |
| Framework | The Umpire code in `src/framework/`: the core and the components. Not a .NET assembly, and not an external part | `src/framework/Kernel/`, `src/framework/Components/` |
| Pack | One architecture: its definition and its kernel. A NuGet package is a "package" | `src/packs/Vsa/`, `VsaDefinition`, `VsaKernel` |
| Pack variant | A pack whose architecture inherits the architecture of another pack and adds parts and rules | `App/Packs/Ecs/`, `EcsDefinition : VsaDefinition` |
| VSA | The Vertical Slice Architecture pack | `Umpire.Vsa.*`, `VsaDefinition` |
| Facts | The facts of the types of one project that each compile writes | `State/Facts/<Project>.facts.json`, `ProjectFacts` |
| Architecture | The loaded model of a block: the inputs, the types and the map. "Model" has no own meaning | `Umpire.CheckModel.Architecture` |
| State | The `State/` folder of the evaluation files | `State/Definitions/`, `State/Facts/` |

## Apps and hosts

| Term | Meaning | Code names |
|---|---|---|
| App | A block that runs. Its app class is the check entry and the lifecycle of one run: `AppBuilder<TApp>.WithHost(host).Run()` gives the running app, and `app.Stop()` stops it | `App`, `App<TKernel>`, `AppBuilder<TApp>`, `IApp`, `NotesApp`, `EngineApp`; the root record `App` |
| Host | The platform of an app, with its own concept record and package. The host class builds the services and disposes them. It does not run or wait | `AppHost`, `WebHost`, `ConsoleHost`, `LocalHost`; the layer record `Host` |
| Core | The core block: free base code that each app has, with no layer. `Core` installs the core services, then the kernel of the pack installs the layers | `src/framework/Kernel/`, `Core` |
| Scope | One DI scope that a host opens for one client, with its own bus and thread. A long scope joins the router and gets the events of other scopes. A short scope does not | `IServiceScope`, `ScopeContext`, `JoinRouter()`; long: a Blazor circuit, a `LocalHost` run; short: an `/api` request, a console run |
| Stop request | A call from app code that stops the app with an exit code | `AppStop.Request` |
| Registration | One entry in the `IServiceCollection` of an app | `AddScoped`, `AutoRegistration`, `AddPipeline`, the `Add<Name>(services, types)` extensions |
| Service implementation | A pair of a service type and its implementation type that `AppTypes` finds. It is not registered yet | `ServiceImplementation`, `AppTypes.Implementations` |

## Block kinds

| Kind | Meaning | Example |
|---|---|---|
| App | The root of the app code. It runs, and its app class is the check entry | `App/`, the root record `App`, `NotesApp`, `EngineApp` |
| Definition root | The root of the definition class of a block, with its records and externals | `Definition/`, the root record `Definition` (alias `DefinitionRoot`) |
| Pack | A block with one architecture and its kernel | `src/packs/Vsa/`, the record `Pack` |
| Core | Free base code that each app has, with no layer. It owns the hosts | `src/framework/Kernel/`, the root record `Core`, `Definition<TKernel>` |
| Kernel root | The layer bases of a pack: the `kernel` part of `Define` | `src/packs/Vsa/Kernel/`, the record `Kernel` |
| Component | Code that travels together, with no entry point. A kernel can install it by name | `src/framework/Components/Messages/` (`MessagesComponent`), `src/engine/Versions/` |
| Module | A component that the host installs. It ships with the app | A feature module, a plugin module |
| Slice | An owned block of a feature. It has no entry, and it does not travel | `App/Features/<Feature>/Slices/<Slice>` |

Each block kind has a concept record on the base `Block`. The record and the runtime class are one concept in two forms, so they have the same short name: `Module`, not `ModuleBlock`. `Umpire.Architecture.Blocks` has `App`, `Definition`, `Kernel` and `Component`. `Umpire.Kernels.Blocks` has `Core`, `Module` and `Pack`. `Feature`, `Plugin` and `Slice` are VSA records. A component can have a layer shape. That does not make it a module. A plugin is a VSA module kind: the base of the same layers in each module. See `blocks.md`.

## Definition terms

| Term | Meaning | Code names |
|---|---|---|
| Block | A folder tree of code with one entry. A block concept is the concept form of a block kind | `Block` (the base of the block records), `Block<TDefinition>` (the check entry) |
| Independent block | A block with its own definition and check entry, for example an app or a pack | None |
| Owned block | A block that gets its shape from the definition around it, for example a feature module | None |
| Install point | The class or method that tells the host what to install from a block | `Kernel.Configure`, `Module.Configure`, `AppHost.Configure` |
| Block folder | The folder where a definition applies: the folder of the nearest check entry, or `--block` | `UmpireBlock` |
| Check entry | The pointer from a block to its architecture. Each block has one | An app class, a `Block<TDefinition>` subclass, the `AssemblyMetadata` `Umpire.Architecture`, the key `umpire.architecture` in a `.umpireconfig` file |
| Block place | A folder that an outer definition marks as the place of another block. The place gets the body of the record | `AddBlock<T>()`, `AddBlockGroup<T>()` |
| Overlay | A part that a definition adds to each placed part of a concept | `For<T>().Add<TPart>()`, `For<T>().ExtendedBy<TBlock>()` |
| Owner | The architecture that a concept belongs to. Only the owner or a derived architecture can place it | `OwnedBy`, `IOwnedBy<T>`, `Concept<TOwner>` |
| Concept | A kind of part that a definition names. It has data only | `Concept`, `External`, `Block`, `Layer`, `OfTypes` |
| Part | One place in the folder tree of a definition | `Part`, `IPartChain` |
| Part group | A part with one instance for each child folder. "Group" has no other meaning here | `AddGroup<T>()`, `AddBlockGroup<T>()`, `NamedAfterGroup()` |
| Layer | A VSA concept for one kind of code, with its base in the kernel root of the pack | `Layer`: `Domain`, `Requests`, `Events`, `Commands`, `Presenters`, `Views`, `Infrastructure`. The core concepts `Host` and `Hosts` |
| Module | A module of the app: a feature module or a plugin module. The record `Module` is the concept. The module class is at the top of the module folder, and it binds to the module part | The record `Umpire.Kernels.Blocks.Module`, the class `Umpire.Kernels.Module` |
| Module kind | A group of modules with one shape. Each module kind record inherits `Module` | `Feature`, `Plugin`, the `EcsFeature` of a pack variant |
| External | A part with no source: a DLL. Two origins: an Umpire DLL, with its facts and definition files, and a vendor DLL | `External`, `Part.IsExternal` |
| Module class | The one class at the top of a module folder that inherits `Umpire.Kernels.Module`. It binds to the module part | `HasTypes<Umpire.Kernels.Module>().Exactly(1)` |
| System assembly | A .NET assembly that the engine does not load from the app: `System.*`, `Microsoft.*`, `netstandard`, `mscorlib` | `BinDll.IsSystem` |
| Queries | The answers of the rules on plain facts (`src/check/Queries/`) | `PartOf` (which part), `DecisionFor` (allow or deny), `ContentCheck` |
| Count | A rule statement that counts the types of a concept in each instance of a group, the types that take each type of a part, or the types that inherit a runtime type | `Has<T>()`, `HasTypes<T>()` |
| Match | A rule statement that a type takes a type argument of a concept, in the same instance of a group | `Takes<T>().InSame<G>()` |

## Messages

| Term | Meaning | Code names |
|---|---|---|
| Kind | Always "kind of X": one of a fixed set of shapes of X. Write the noun: block kind, module kind, message kind, rule kind | `Add<Kind>Handlers`, the block kind records, `Feature`, `Plugin` |
| Message kind | Command, request or event | `ICommand<T>`, `IRequest<T>`, `IntegrationEvent` |
| Message role | The place of a type in one message kind: contract, handler or hook. A role part binds by its base type | The abstract concepts `Contract`, `Handler`, `Hook`; the parts `Requests.Contracts`, `Commands.Handlers`, `Hooks` |
| Bus | The router of each message: it owns the pipelines and the behaviours, one for each scope | `IBus` |
| Publish | Give a message to the bus. The bus runs it in each pipeline of its handlers. The responder gives the value | `IBus.Publish` |
| Behaviour | A class that the bus runs for a message: a handler, a validator or a hook | `IBehaviour` |
| Responder | The one handler of a message that gives its response | `IHandler<TMessage, TResponse>` |
| Reaction | A handler with no response. A message has any number of them | `IHandler<TMessage>` |
| Trigger scope | When a validator or a hook runs: around each handler, one time in each pipeline, or one time for each publish | `TriggerScope` |
| Hook | A Before or After hook of a message type, for each message kind. It is in its own slice | `BeforeHook<T>`, `AfterHook<T>`; the part `Hooks` |

## Engine terms

| Term | Meaning | Code names |
|---|---|---|
| Job | One call of the engine: one command with its handler, one input and one report. The evaluation job evaluates one block. The compile job runs in the analyzer, in each compile | `EvaluationJob`, `CompileJobRequest`, `Report` |
| Job step | One step of a job: one feature module of the engine with one command | `JobStep<TResult>` |
| Rule ID | `UMP` and six digits: area (2), set (2), case (2). Area `01` analyzer, `02` architecture, `03` engine run | `UMP030401` |
| Build properties | The MSBuild properties that the analyzer reads (`build_property.*`) | `BuildProperties` |

## Tool terms

| Term | Meaning | Code names |
|---|---|---|
| Template group | The template files of one `umpire` command | `TemplateGroup` |
| Setup task | One change that `umpire init` and `umpire new app` make to an app | `SetupTask`, the list `SetupTasks` |

## General words

These words have their plain English meaning. They have no entry. Write the full name of the thing.

| Word | Write |
|---|---|
| check | The verb. For the run of the rules, write "evaluation" |
| step | "Job step", "pipeline step", or the step of a sequence |
| source, entry, root | "Fact source", "check entry", "definition root" |
| bind, binder | "Part binder", "type binder", "data binding" |
| framework, for a .NET assembly | "System assembly" |
| framework, for a DLL part | "External" |
| registration, for a found type pair | "Service implementation" |

## Renames in step 8

Step 8 renames each type in this section. Types that steps 1 to 7 make get their final name in their creator PR.

<details>
<summary>PR 8.1 · rules, findings, severity</summary>

| Name today | Name after step 8 |
|---|---|
| `ArchCheck` | `BlockRule` |
| `AreCheck` | `AreRule` |
| Folder `Model/Domain/Rules` | `BlockRules` |
| `CodeRule`, module `CodeCheck` | `LocalRule`, module `LocalRules` |
| "Code rule", "analyzer rule" in the docs | "Local rule" |
| `Umpire.Architecture.Rule` | `UsageRule` |
| `KernelRule`, `VsaRule` | None: each local rule sets its pack |
| `DataCheck`, `CodeNotice` | Validators, one for each code |
| `ContentCheck` | `ContentAnswer` |
| Rule ID "group", `CodeRule.Number` | "Set", `Case` |
| `Report`, `JobReport` | One `Report` |
| `FindingKind.Data` | `FindingKind.Input` |
| `FindingSeverity`, `MessageCheckLevel` | `Severity` |
| `MessageChecks` | `MessageLogs` |
| `ReportMode` | `CheckMode` |
| `CheckSettings`, static class `CheckMode` | `CheckConfig` |

</details>

<details>
<summary>PR 8.2 · messages, jobs</summary>

| Name today | Name after step 8 |
|---|---|
| Core `IRequest<T>` (host entry) | `ICommand<T>` |
| VSA `ICommand<T>` (module to module) | `IRequest<T>` |
| `JobOperation<T>` | `JobStep<T>` |
| `IResponse` in the VSA pack | `IResponse` in the messages component, forced by `IMessage<TResponse>`. `Unit` implements it |
| `BuildJobRequest`, `CheckJobRequest` | One `EvaluationJob` with a `Build` option |
| Job step names in the docs and the log | The command names |
| Project `Engine`, namespace `UmpireEngine` | `Umpire.Engine` |

</details>

<details>
<summary>PR 8.3 · config, build properties</summary>

| Name today | Name after step 8 |
|---|---|
| `ModuleSettings`, `ISettingsProvider` | `ModuleConfig`, `IConfigProvider` |
| `NoSettings`, `UmpireConfigSettings` | `NoConfig`, `UmpireConfigProvider` |
| Concept `Module.Settings` | `Module.Config` |
| `ModelSettings` | `BuildProperties` |
| `ExportModelCommand` | `ExportDefinitionCommand` |
| `--model true` | `--no-build` |
| Namespace `Umpire.CheckModel` | `Umpire.Rules` |

</details>

<details>
<summary>PR 8.4 to 8.6 · blocks, externals, tests</summary>

| Name today | Name after step 8 |
|---|---|
| Two `FolderAlias` records with the same fields | One `FolderAlias` |
| `TypeTag`, `Trait` | Subtypes of one base `Tag`. Merge them if the values are the same |
| Installer class `Core` | `CoreServices` |
| `CheckModel.Binder` | `PartBinder` |
| `UmpireLibraries`, `EngineLibraries`, `ConfigLibraries` | `UmpireDlls`, `EngineDlls`, `ConfigDlls` |
| `VersionLibraries`, `FilesLibraries` | `VersionDlls`, `FilesDlls` |
| "Packs" for NuGet packages | "Packages" |
| `SdkCodes`, `SdkCodeTests` | None: the build generates `Umpire.Codes.props` from the code |

</details>

## Open questions

- Facts reader: `DllReader` or `BinReader`? PR 6.3 decides.
- Finding forms: do `ContentResult` and `BlockEntry.Problem` become `Finding`? Examine them with the SARIF notices.
- `UMP0303xx` (blocks): is each code a rule or a validator?
- Pipeline validator: how does a validator give a warning and let the handler continue?
