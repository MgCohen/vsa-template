# Repository layout: architecture, framework, packs, engine and tools

Umpire has five groups of code, and each group has one top folder. The definition API references only the markers (its build gets the polyfill of the package `Umpire`, the style switches of the repository and the analyzer entry of the engine, as each framework project does), and the kernel and the components know no layer, so a second architecture uses them with no VSA package. Apps use VSA. The framework uses layers of projects.

To make a first app and fix a first rule error, see [getting-started.md](getting-started.md).

## Groups

| Group | Folder | Purpose | Who selects it |
|---|---|---|---|
| Architecture | `src/architecture/` | The definition API and the rule answers | Each pack and the engine |
| Framework | `src/framework/` | The kernel and the components | Kernel: always; components: the pack |
| Packs | `src/packs/<Name>/` | One full architecture: definition, bases, rules | The app: one for each app |
| Engine | `src/engine/` | The rule engine: the core library and the console entry (`Entries/Console/`) | `tools/net8.0/` of the package `Umpire.Engine` |
| Tooling | `src/tooling/` | The `umpire` tool (a VSA app and a checked block), its file library (`src/tooling/Files/`, which the engine also uses) and its templates (`src/tooling/Templates/`) | The developer |
| Tools | `tools/` | The bundle packages (`src/packages/`), with the build files of the packages, `Umpire.Engine` and the source mode, and the release archive (`scripts/archive/`) | The developer |

```mermaid
flowchart BT
    Architecture["src/architecture/"]
    Kernel --> Messages["src/framework/Components/Messages"]
    Kernel --> Config["src/framework/Components/Config"]
    Hosts["src/framework/Hosts"] --> Kernel
    Versions --> Kernel
    Vsa["src/packs/Vsa"] --> Kernel["src/framework/Kernel"]
    Vsa --> Messages
    Vsa --> Architecture
    Engine["src/engine/"] --> Vsa
    Engine --> Versions
    Console["src/engine/Entries/Console"] --> Engine
    Cli["tooling"] --> Versions["src/engine/Versions"]
    Cli --> Vsa
    Cli --> Files["src/tooling/Files"]
    Engine --> Files
```

## Shipped files

The projects of the groups are for development: their references enforce the layers. They are not packages. The bundle projects in `src/packages/` compile the same source files into the shipped DLLs:

| Package | DLL | Source projects | Depends on |
|---|---|---|---|
| `Umpire` | `Umpire.dll` (`netstandard2.0`) | Kernels (with `Markers/`, `Utility/` and the bus in `Messages/`), Config, the message contracts: the core | `Umpire.Engine` (for its analyzer) |
| `Umpire.Vsa` | `Umpire.Vsa.dll` (`netstandard2.0`) | Each VSA layer base, `VsaKernel`, `Plugin` and the composition (`src/packs/Vsa/Kernel/`, with no views): the VSA kernel. The JS commands of the JsInterop plugin (`src/packs/Vsa/Plugins/JsInterop/Contracts/`) | `Umpire` |
| `Umpire.Definition` | `Umpire.Definition.dll` (`netstandard2.0`) | Architecture, Kernels.Definition (with the queries in `Queries/` and the internal path helpers in `Paths/`) | `Umpire` |
| `Umpire.Vsa.Definition` | `Umpire.Vsa.Definition.dll` (`netstandard2.0`) | Umpire.Vsa (`src/packs/Vsa/Definition/`) | `Umpire.Definition`, `Umpire.Vsa` |
| `Umpire.Web` | `Umpire.Web.dll` | Umpire.Hosts.Web, Umpire.Vsa.Views, Umpire.Vsa.Plugins.JsInterop | `Umpire.Vsa` |
| `Umpire.Console` | `Umpire.Console.dll` | Umpire.Hosts.Console | `Umpire` |
| `Umpire.Binding` | `Umpire.Binding.dll` (`netstandard2.0`) | Umpire.Components.Binding (`src/framework/Components/Binding/`) | `Umpire` |
| `Umpire.Testing` | `Umpire.Testing.dll` | Umpire.Vsa.Testing.Unit | `Umpire.Vsa`, `Umpire.Definition`, `Umpire.Vsa.Definition` |

### Packages of each DLL

Each shipped DLL may reference only the packages in its row. A source-only package compiles into the DLL and ships no DLL.

| DLL | Packages it may reference | Source-only packages |
|---|---|---|
| `Umpire.dll` | `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Logging.Abstractions`, `System.Reflection.Metadata` | None |
| `Umpire.Vsa.dll` | None (it gets the packages of `Umpire.dll`) | None |
| `Umpire.Definition.dll` | None (it gets the packages of `Umpire.dll`) | None |
| `Umpire.Vsa.Definition.dll` | None | None |
| `Umpire.Web.dll` | The framework `Microsoft.AspNetCore.App` | None |
| `Umpire.Console.dll` | None | None |
| `Umpire.Binding.dll` | `Microsoft.Extensions.DependencyInjection.Abstractions` | None |
| `Umpire.Testing.dll` | `NUnit`, `NSubstitute`, the framework `Microsoft.AspNetCore.App` | None |
| `Umpire.Engine.dll` (engine core) | `Microsoft.CodeAnalysis.CSharp` (the compiler gives it in the analyzer), `System.Reflection.MetadataLoadContext`, `System.Text.Json` (with `System.Text.Encodings.Web`) | `Polyfill` |
| `Umpire.Engine.Versions.dll` | `System.Text.Json` (with `System.Text.Encodings.Web`) | `Polyfill` |
| `Umpire.Engine.Analyzer.dll` | `Microsoft.CodeAnalysis.CSharp` (the compiler gives it) | None |
| `umpire-engine.dll` | `Microsoft.CodeAnalysis.CSharp`, for the engine core (`net8.0` has `System.Text.Json` in the box) | None |
| `Umpire.Files.dll` (`netstandard2.0` and `net8.0`) | None | `Polyfill` (the `netstandard2.0` build) |

Rules of the table:

- The analyzer folder of the package `Umpire.Engine` holds no `Microsoft.CodeAnalysis*.dll` and no `System.*.dll` except `System.Reflection.MetadataLoadContext.dll`, because the compiler gives them. Thus the engine core references `Microsoft.CodeAnalysis.CSharp` as the analyzer entry does: at `UmpireAnalyzerRoslynVersion`, with `PrivateAssets="all"`. The console entry references it for its runtime. A package that the compiler does not give, or a newer version of one that it gives, must not reach this folder or a DLL that the compiler loads. Thus `System.Text.Json` and `System.Text.Encodings.Web` come from the compiler in the analyzer, and from the runtime in `umpire-engine`.
- `Umpire.Files.dll` (namespace `Umpire.IO`: `SafeFile`, `FileHash`; namespace `Umpire.Files`: `TextFile`) has two targets with one API. `SafeFile` and `FileHash` are internal, with an `InternalsVisibleTo` row for each user (`Umpire.Engine`). The `netstandard2.0` build goes with the engine core into `analyzers/dotnet/cs/` of `Umpire.Engine`. The `net8.0` build goes into `tools/net8.0/` of `Umpire.Engine` and into the tool. The pack of `Umpire.Engine` takes each DLL of the entry output folders, so the DLL needs no own row in the pack. Only the `net8.0` build saves the facts (`UmpireSaveFacts`).
- `Umpire.Engine.dll` and `Umpire.Engine.Versions.dll` take the newer .NET APIs from the source-only package `Polyfill` (`Directory.Build.props`). The facts leave out the types of the package, as they leave out the types of a referenced DLL. The folder walk of the engine uses `Directory.EnumerateFiles` with `EnumerationOptions` from that package, so the engine has no `Microsoft.Extensions.FileSystemGlobbing.dll`. The engine has no polyfill folder of its own. The file hash comes from `FileHash` of `Umpire.Files`.

The core `Umpire` holds no pack and no definition code. The VSA kernel is in `Umpire.Vsa`, so an app with another pack and no web host gets no VSA code and no VSA rule. The definition code is check-time code, so it is in the two definition packages. The views and the VSA test bases stay in `Umpire.Web` and `Umpire.Testing`, so these two packages depend on `Umpire.Vsa`.

The VSA kernel uses internal members of the kernel and of the messages, as the runtime projects do (`InternalsVisibleTo` of `Umpire.Kernels` to `Umpire.Vsa.Composition`, and to `Umpire.Vsa.Handlers` and `Umpire.Vsa.Handlers.Events`, for the bus in `src/framework/Kernel/Messages/`). Thus `Umpire.dll` gives its internals to `Umpire.Vsa`. The source project of the VSA definition has the name `Umpire.Vsa`, and a solution cannot hold two projects with one name. Thus the bundle project of `Umpire.Vsa` is `src/packages/Vsa/Umpire.Vsa.Kernel.csproj`, and it sets `AssemblyName` and `PackageId` to `Umpire.Vsa`. The bundle map `src/packages/Umpire.Bundles.props` gives each bundle with its project file (`ProjectFile`), its source projects (`Parts`) and the bundles that it depends on (`DependsOn`). It is the one list of the bundles: the bundle projects, the source mode and the analyzer restore read it.

The package `Umpire` depends on `Umpire.Engine`, which holds the analyzer entry of the engine and each DLL that it loads in `analyzers/dotnet/cs/`. The entry is the only Umpire analyzer. The VSA rules select their pack by namespace (`VsaRule.PackNamespace`, `PackSelection` in the analyzer entry): with no code entry, a reference to the assembly `Umpire.Vsa` selects VSA.

Each bundle compiles the source files of its parts (`src/packages/Directory.Build.targets`), so a new file of a part is in the bundle with no change. `BundleSourceTests` makes sure that no source file is in two bundles. `_UmpireUseBundle=true` (private) makes the source mode (`src/packages/SourceMode/`) reference the bundle projects. Only the pack of `Umpire.Engine` sets it: a repository app built with it gives `UMP030001` for each framework block, because the check entries of those blocks are in the runtime DLLs. The package `Umpire.Engine` builds its rule engine so, because the engine loads the definition of an app and its `Definition` type must come from the same `Umpire.Definition.dll` as the definition of the app. The source build of the engine stays on the runtime projects, so it reads the fixtures of this repository. In one assembly, a `protected internal` member cannot be overridden as `protected`, so the bases of `Definition` and `Concept` use `protected` members and internal call methods.

## Layout rules

Ask the questions in this order. The first "yes" gives the place of a file.

| # | Question | If yes |
|---|---|---|
| 1 | Does it ship in a package or in the release archive? | `src/<area>/` |
| 2 | Does it test the product? | `tests/` |
| 3 | Is it a dev or release script? | `scripts/` |
| 4 | Does MSBuild or the SDK find it by walking up? | The root |
| 5 | Is it repo text: readme, agent guide, docs, CI? | The root, `docs/`, `.github/` |

Inside `src/`:

| # | Rule |
|---|---|
| R1 | One folder for each product area. An area holds blocks. |
| R2 | One block is one folder: the unit that the engine checks. |
| R3 | In a block, each root goes to one DLL kind: the runtime, `Definition/`, `Tests/`. A part that needs a platform (`Vsa/Kernel/Views/`) ships in the DLL of that platform. A platform host is a block of its own (`src/framework/Hosts/`). |
| R4 | A DLL can merge the same root kind from many blocks. |
| R5 | A package compiles the files of the source projects that the bundle map names. It lists no folder. |
| R6 | One source file goes into exactly one DLL. |
| R7 | One `.umpireconfig` for each block, in the block folder. Never one at the repo root: the nearest file is the block root. |

The bundle targets enforce R5. `BundleSourceTests` enforces R6.

## Kinds of block

Each group holds blocks of one or more kinds: app, definition, pack, kernel, component, module and library. The kinds, their entries and the composition guidelines are in `blocks.md`. The terms are in `vocabulary.md`.

## Where a new part goes

This table is a guideline. **Not enforced in 0.1.0.**

| You add | Folder |
|---|---|
| A type of the definition API | `src/architecture/` |
| A rule question on plain data | `src/framework/Kernel/Definition/Queries/` |
| A type that each app needs to start | `src/framework/Kernel/` |
| A free block for two or more packs | `src/framework/Components/<Name>/` |
| A new architecture | `src/packs/<Name>/`: `Definition/`, `Kernel/`, `Tests/` |
| A pack variant of an app | `App/Packs/<Name>/` of the app (`pack-variants.md`) |
| A new fact of a built app | `src/engine/App/Plugins/Facts/`, behind a fact source (`IFactSource<TQuery, TFacts>`) |
| An operation of the engine | `src/engine/App/Features/<Operation>/`: one feature module, one command |
| A job of the engine | `src/engine/App/Features/Jobs/Slices/<Name>Job/`: one request and its handler |
| A tool command | A slice in `src/tooling/App/Features/<Module>/Slices/<Command>/`: a request, a response and a handler |

## Where the rule answers are

```
engine CheckBlock operation (src/engine/App/Features/Model)
├─ facts files of the compile                    analyzer entry: CompileFacts
├─ facts of an External DLL                      library facts: <Assembly>.facts.json next to the DLL
└─ model rules on the architecture               Model domain: Rules/

ArchitectureTest<T> (a test of a definition, src/packs/Vsa/Tests/Unit)
├─ reflection: the base types of one type        TypeFactsOf
└─ ResolvedDefinition.Place, DecisionFor          kernel definition, Queries: PartOf, ResolvedDefinition
```

The queries (`src/framework/Kernel/Definition/Queries/`) take plain facts (`TypeFacts` of the definition API: file, assembly, base types, the type arguments of the base types, uses), so a tool with no DLL reader can ask the same questions. They use only the definition API and `Umpire.Utility`, so they ship in `Umpire.Definition.dll`. The engine and the definition test base (`src/packs/Vsa/Tests/Unit/` and the package `Umpire.Testing`) ask the same code, and a test project gets no engine module. `src/engine/Versions` (`Umpire.Engine.Versions`) has no pack reference. The engine app and the `umpire` tool bundle it for the version check.

The runtime references no definition code. The type helpers `LoadedTypes` and `ClosedBase` are in `src/framework/Kernel/Utility/` (the part `KernelParts.Utility`). The check-time path helpers are internal types in `src/framework/Kernel/Definition/Paths/`, so they ship in `Umpire.Definition.dll`: `PathText`, `FolderWalk` and `IgnoredFolders` (namespace `Umpire.IO`: the one case rule and compare of the file system paths, the walk up, and the one folder policy), `CompilerNames` (namespace `Umpire.Utility`), and the State folder types `RootConfig`, `StateLayout`, `StatePaths` and `FactsPaths` (namespace `Umpire.Config`). The engine, the analyzer entry, the version check and the definition test base use them through `InternalsVisibleTo`. The runtime keeps only the `.umpireconfig` reader (`UmpireConfig`). In the engine definition, `Domain` (and so `Domain.Shared`) can use the definition code (`EngineLibraries`), and `Infrastructure` can use `KernelParts.Utility`. The definition API is portable and reads no DLL.

## Two kinds of type

| | Definition (data for the engine) | Runtime (logic) |
|---|---|---|
| Generic | `Definition`, `Definition<TKernel>`, `Concept`, `External`, `Host`, `Hosts`, the block kind records (`Umpire.Architecture.Blocks`: `Block`, `App`, `Definition`, `Kernel`, `Component`; `Umpire.Kernels.Blocks`: `Core`, `record Module : Component`, `Pack`), `MessagesComponent` | `App`, `AppHost`, `Kernel`, `Core`, `class Module`, `AppTypes` |
| VSA | `VsaDefinition`, `record Layer : Concept`, the VSA layers, the module kinds `record Feature : Module` and `record Plugin : Module`, `UmpireLibraries` | `VsaKernel`, `class Plugin : Module` |

- The definition names a runtime class only by its `Type`, for example `rules.For<Module>(Depth.Self).HasTypes<Umpire.Kernels.Module>().Exactly(1)`. Where two types have the same name, write the full name of the runtime class, or use an alias, for example `using VsaKernel = Umpire.Vsa.Composition.VsaKernel;`.
- A class at the top of a block folder binds to the block part, for example the module class of a feature module binds to `Feature`.
- A runtime `Module` has `Name`, `Order`, the public `Install(IServiceCollection, ModuleSettings)` and the protected `Configure(IServiceCollection)`. The kernel finds each one, sorts them by `Order`, then by name, and calls `Install`. A `Plugin` has `Order` 0, and a `Module` has `Order` 1.

## How the kernel starts an app

```
AppBuilder<TApp>.WithHost(host).Run()    Umpire.Kernels: the entry gives a new host with its arguments
├─ start
│  ├─ AppHost.CreateServices()            open: plain, console or web
│  ├─ Composer.Compose(services)          fixed
│  │  ├─ Core.Install                     the core services
│  │  ├─ Kernel.Install                   Kernel.Configure (VsaKernel: the VSA layers)
│  │  ├─ Module.Install                   each module of WithModules, in Order, then by name
│  │  ├─ the steps                        the host step (AppHost.Configure), then WithServices and WithStep
│  │  └─ DefaultLogging                   the null logger, if no logger exists
│  ├─ AppHost.BuildProvider(services)     open
│  └─ AppHost.Start(services, stop)       open: the host work and its stop sources
├─ return the running app
└─ the stop                               OnStop, then AppHost.Dispose, then app.Completion
```

See `composition.md` for each step.

## Second architecture

`tests/Fixtures/Architecture/LayeredApp` has three concepts, `Ui`, `Logic` and `Data`, and no VSA type. `tests/Architecture.Tests/LayeredAppTests.cs` checks it with the same engine.

## Non-goals

- No VSA code in a host. Reason: the hosts read only `Operation` and `IOperationConverter`, so another architecture can use `WebHost` and `ConsoleHost` with its own converter.

## Open questions

- The engine app as a bootstrap: built on the last released Umpire, not on the source.
- The place of `Versions` (library or plugin).
- A pack variant in this repository: `src/packs/<Base>.<Variant>/`, or another folder.
- The checks that only one pack needs: `src/packs/<Name>/Checks/`.
- The templates of each pack: `src/tooling/Templates/<Pack>/`.
- The group folders (`src/framework/`, `src/packs/`, `tools/`): what they are, and if they stay.
- A source folder (`src/`) for all code, so that the repository root holds only a small number of folders.
- The place of `src/packs/`: at the top of the code folder, or under another folder.
- The place of `src/architecture/`: each other group uses it, so a top folder can be wrong for it.
