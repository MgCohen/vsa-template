# Repository layout: architecture, framework, packs, engine and tools

Umpire has five groups of code, and each group has one top folder. The definition API references no project (its build gets the polyfill of the package `Umpire`, the style switches of the repository and the analyzer entry of the engine, as each framework project does), and the kernel and the components know no layer, so a second architecture uses them with no VSA package. Apps use VSA. The framework uses layers of projects.

To make a first app and fix a first rule error, see [getting-started.md](getting-started.md).

## Groups

| Group | Folder | Purpose | Who selects it |
|---|---|---|---|
| Architecture | `src/architecture/` | The definition API | Each pack and the engine |
| Check | `src/check/` | The check logic (`Umpire.Check`): the compiled form of a definition, the facts of a type, the rule answers and the path helpers | The engine and the definition test base |
| Framework | `src/framework/` | The kernel and the components | Kernel: always; components: the pack |
| Packs | `src/packs/<Name>/` | One full architecture: definition, bases, rules | The app: one for each app |
| Engine | `src/engine/` | The rule engine: the core library and the console entry (`Entries/Console/`) | `tools/net8.0/` of the package `Umpire.Engine` |
| Tooling | `src/tooling/` | The `umpire` tool (a VSA app and a checked block), its file library (`src/tooling/Files/`, which the engine also uses) and its templates (`src/tooling/Templates/`) | The developer |
| Packages and scripts | `src/packages/`, `scripts/` | The bundle packages (`src/packages/`), with the build files of the packages, `Umpire.Engine` and the source mode, and the release archive (`scripts/archive/`) | The developer |

```mermaid
flowchart BT
    Architecture["src/architecture/"]
    Kernel --> Messages["src/framework/Components/Messages"]
    Kernel --> Config["src/libraries/Config"]
    Hosts["src/framework/Hosts"] --> Kernel
    Versions --> Kernel
    Vsa["src/packs/Vsa"] --> Kernel["src/framework/Kernel"]
    Vsa --> Messages
    Vsa --> Architecture
    Check["src/check/"] --> Architecture
    Check --> Config
    Engine["src/engine/"] --> Vsa
    Engine --> Check
    Engine --> Versions
    Console["src/engine/Entries/Console"] --> Engine
    Cli["tooling"] --> Versions["src/engine/Versions"]
    Cli --> Vsa
    Cli --> Files["src/tooling/Files"]
    Engine --> Files
```

## Paths

| Path | Purpose |
|------|---------|
| `src/architecture/` | Umpire.Architecture: the definition API (`Definition`, `DefinitionConfig`, `Roots`, `Concept`, `External`, `Part`, `PartFind`, `IPartChain`, `RuleBook`, `PartOptions`), the block kind records in `Concepts/Blocks/` (namespace `Umpire.Architecture.Blocks`: `Block`, `App`, `Definition`, `Kernel`, `Component`), the core concepts `Host` and `Hosts`, ownership (`OwnedBy`, `IOwnedBy<T>`, `Concept<TOwner>`), the check entry base `Block<TDefinition>`, the trait terms (`TraitTerm`) and `TypeRef`. `Definition/` holds the definition of the API block (`ApiDefinition`, `ApiParts`, namespace `Umpire.Kernels`), and the check entry of `Umpire.Architecture.csproj` names it. No DLL reader. It references no project. The check logic is in `src/check/` (next row). The build also adds files and settings: the root `Directory.Build.props` gives it `src/packages/Umpire/build/Polyfills~/IsExternalInit.cs` and the style switches of the repository (the rules are in the root `.editorconfig`), and `Directory.Build.targets` gives it the analyzer entry of the engine, as for each framework project |
| `src/libraries/` | The libraries below the kernel and the definition API. Each one is a block with its own `.umpireconfig`, and it ships in a bundle package. `Types/` (Umpire.Types, no project reference): `LoadedTypes` and `ClosedBase` (namespace `Umpire.Utility`), `OpenGenerics`, `ConstraintTypeArguments` and `ServiceImplementation` (namespace `Umpire.Kernels`). It ships in `Umpire.dll`. `Umpire.Kernels` references it. `TypeRef` moves into it when it is its own package (E4a). `Config/` (Umpire.Config, no project reference): `UmpireConfig`, the one reader of `.umpireconfig` (TOML, with its own small reader and no package dependency), and `OptionsTable`, the typed read of one options table (`UmpireConfig.Options<T>()`) for code with no kernel. It ships in `Umpire.dll` |
| `src/check/` | Umpire.Check (namespaces `Umpire.Architecture`, `Umpire.IO`, `Umpire.Config` and `Umpire.Utility`, as before the move): the compiled form of a definition in `Rules/` (`Compiler` and its statements, `PartRule`, `Condition`, `Binding`, and the extension methods `Fits` and `Miss` of `TraitTerm`), the facts of a type in `Types/` (`ArchType`, `SourceType`, `Lineage`, `Relation`), the answers of the rules on plain data in `Queries/` (`ResolvedDefinition`, `PartOf`, `DecisionFor` and the content answers; no check examines the counts, the matches and the block places), and the internal check-time path helpers in `Paths/`: `PathText` (namespace `Umpire.IO`: the one case rule, equality, full path, at-or-under and relative path of the file system paths), `FolderWalk` and `IgnoredFolders` (namespace `Umpire.IO`), `CompilerNames` (namespace `Umpire.Utility`), and `CheckOptions` and the State folder types `RootConfig`, `StateLayout`, `StatePaths` and `FactsPaths` (namespace `Umpire.Config`). It references the API and `Umpire.Config`: the options read their tables with `UmpireConfig.Options<T>()` (`OptionsTable`). The API gives it `InternalsVisibleTo`. The engine, the version check and the definition test base use it through `InternalsVisibleTo`. The bundle `Umpire.Definition` ships it |
| `src/framework/Kernel/` | Umpire.Kernels: what each app needs to start, with no layer: `Core.cs` (`Core`, the installer of the core services), `Definition/` (Umpire.Kernels.Definition, check-time only: `Definition<TKernel>`, `PackDefinition`, the definitions of the framework blocks; and in namespace `Umpire.Kernels.Blocks` the records `Core`, `Module` and `Pack`), `App/` (`App`, `App<TKernel>`, `AppBuilder<TApp>`, `Composer`, `ICompositionStep`, `IAppEntry<TKernel>`, `IApp`, `AppStop`), `Kernels/` (`Kernel`), `Markers/` (namespace `Umpire.Markers`: `[AutoRegister]` and `[AutoClose]` only), `Hosts/` (`AppHost`, `LocalHost` with its one typed `SendAsync`), `Serialization/` (`ISerializer`, `Converter<TBase>`, `IFormat`, `JsonFormat`: the one reader of the inputs of the app; `AddSerializer` scans the converters), `Messages/` (namespace `Umpire.Messages.Handlers`, the part `KernelParts.Messages`: the message bus, with the pipelines, the hub (`Pipelines`, `MessageHub`, `HubStep`), the steps, the validators and the runners), `Modules/` (`Module`), `Scan/` (`AppTypes`), `Services/`, `Utility/` (namespace `Umpire.Utility`: `KebabCase`). |
| `src/framework/Hosts/` | The platform hosts, each one a component block with its own DLL: `Web/` (Umpire.Hosts.Web: `WebHost`, `ViewsRoot`, ships in `Umpire.Web.dll`) and `Console/` (Umpire.Hosts.Console: `ConsoleHost`, ships in `Umpire.Console.dll`). They derive from `AppHost` of the kernel |
| `src/framework/Components/` | Optional blocks that an architecture takes. `Messages/`: `Contracts/` (Umpire.Messages.Contracts: `IMessage<T>`, `IRequest<T>`, `IResponse`, `Effect`, `IEvent`, `IBus`, `Envelope`, `Result`). The message bus is in the kernel (`src/framework/Kernel/Messages/`) |
| `src/packs/Vsa/` | The VSA pack: `Definition/` (Umpire.Vsa.Definition: `VsaDefinition<TKernel>` and `VsaDefinition`, its form for `VsaKernel`, `Layer`, the VSA layers, the module kinds `Feature` and `Plugin` and the External `UmpireLibraries` in `Concepts/`), `Plugins/JsInterop/` (the JsInterop plugin: `JsCommand<TResult>` and the native JS commands in `Commands/`, which ship in `Umpire.Vsa.dll`, and `JsInteropPlugin` with the open handler `JsCommandHandler<TResult>`, which ship in `Umpire.Web.dll`; see `docs/js-interop.md`), `Kernel/` (Umpire.Vsa, one project: `VsaKernel.cs` with the class `VsaKernel`, the message kind folders `Requests/`, `Events/`, `Commands/` with the contract and handler bases, and the layer bases `Domain/`, `Infrastructure/`, `Presenters/`; `Views/` is the project Umpire.Vsa.Views) and `Tests/` (`Unit/`: Umpire.Vsa.Testing.Unit, with `VsaUnitTest`, `ArchitectureTest<TDefinition>` and `VsaArchitectureTest`. `VsaUnitTest` starts the app of the test on a `LocalHost` (`UnitTestApp<VsaKernel>`, `UnitTestHost`) and sends each request to the host with `host.SendAsync`. The definition test base asks the queries of the kernel definition, with no reference to the engine. A test project that also references the engine names the test base with the alias `testing`) |
| `src/engine/` | The rule engine app (a VSA app: the jobs in `App/Features/Jobs/`, the operations Build, Blocks, Versions, LoadApp, ExportModel, CheckBlock and CodeCheck, and the plugins Operations and Facts). `App/Features/CodeCheck/`: the code check operation, with each Umpire analyzer rule (`CodeRule`, `KernelRule`, `VsaRule`). Its root project `src/engine/Engine.csproj` is the engine core: one `netstandard2.0` library (assembly `Umpire.Engine`) with `EngineApp`, the jobs, the operations, the plugins, and the check model (`App/Features/Model/`: in `Domain/` the definition data, the architecture, the export and the model rules, with no file I/O; in `Infrastructure/Files/` the state files and the load of the architecture; in `Infrastructure/Export/` the export of the definition API, and the definition file (`DefinitionFile`); the operations ExportModel and CheckBlock; the facts records are in `App/Plugins/Facts/Domain/Shared/ProjectFacts/`, because the analyzer entry makes them). The check model keeps the namespace `Umpire.CheckModel`, so the analyzer uses the same names, and the queries keep `Umpire.Architecture`: they are the exceptions to the namespace rule. The core takes the newer .NET APIs from the source-only package `Polyfill`. `Entries/Console/` (`Engine.Console`, `net8.0`, assembly `umpire-engine`): the console entry. `Entries/Analyzer/` (`Engine.Analyzer`, `netstandard2.0`, assembly `Umpire.Engine.Analyzer`): the analyzer entry, the only Umpire analyzer, with the fact readers of the compile job. `Versions/` (Umpire.Engine.Versions, `netstandard2.0`): the version check `UMP030401`, also in the `umpire` tool. No engine project is a package: the package `Umpire.Engine` (`src/packages/Engine/`) holds the console entry in `tools/net8.0/` and the analyzer entry with each DLL that it loads in `analyzers/dotnet/cs/`. The after-build hook is in `src/packages/Umpire/build/Umpire.After.targets`. See `docs/engine-app.md` |
| `src/tooling/` | The `umpire` tool (package and assembly Umpire.Cli), a VSA app and a checked block: `UmpireTool : App<VsaKernel>`, which `Program.cs` runs on a `ToolHost`, and `ToolHost` is a `ConsoleHost` (`App/Host/`). Each command is a request of a feature module (`App/Features/`), on the plugin `App/Plugins/Commands/`. `Definition/`: the tool definition. `Templates/`: the templates, a block of their own |
| `scripts/testtimes/` | `testtimes.cs`: lists the slowest test projects, classes and tests from the TRX files of a test run. See `docs/testing.md` |
| `scripts/archive/` | `archive.cs`: the release archive `umpire-<version>.zip` (runtime, definition, analyzers, engine and a manifest) from the packed feed. See "Release archive" in `docs/consumers.md` |
| `src/tooling/Files/` | Umpire.Files: the one text file writer of the tool (`TextFile.Write`, `TextFile.WriteAllOrNone`). A new file is LF with no BOM. A changed file keeps its BOM and gets its dominant line ending. A library block: the tool bundles the DLL |
| `src/packages/` | The bundle packages `Umpire`, `Umpire.Vsa` (`Vsa/`, project `Umpire.Vsa.Kernel.csproj`), `Umpire.Definition` (`Definition/`), `Umpire.Vsa.Definition` (`VsaDefinition/`, project `Umpire.Vsa.Definition.Bundle.csproj`), `Umpire.Web`, `Umpire.Console`, `Umpire.Binding` (`Binding/`) and `Umpire.Testing`: each one compiles the source files of its source projects into one DLL. They are the shipped runtime and the shipped definition code. `Umpire/build/` holds the build files of each Umpire project (`Umpire.props`, `Umpire.Shared.props`, `Umpire.After.targets`, `Umpire.Facts.targets`, `Umpire.Codes.props` and the compiler polyfills in `Polyfills~/`: the name ends with `~`, so the engine does not count it as a source folder). `Vsa/build/Umpire.Vsa.props` names the VSA definition for the check. `Engine/` is the package `Umpire.Engine` (the console entry in `tools/net8.0/`, the analyzer entry in `analyzers/dotnet/cs/`). `SourceMode/` is the source mode of this repository, with `Umpire.EngineAnalyzer.targets` (the analyzer items of the entry) |
| `tests/` | Tests of the framework itself, with fixtures. Does not ship |

The test projects, the fixtures and the test helpers are in `docs/test-projects.md`.

## Shipped files

The projects of the groups are for development: their references enforce the layers between projects. The layers inside one project, for example the VSA kernel, have no reference check. The projects are not packages. The bundle projects in `src/packages/` compile the same source files into the shipped DLLs:

| Package | DLL | Source projects | Depends on |
|---|---|---|---|
| `Umpire` | `Umpire.dll` (`netstandard2.0`) | Kernels (with `Markers/`, `Utility/` and the bus in `Messages/`), Config, the message contracts: the core | `Umpire.Engine` (for its analyzer) |
| `Umpire.Vsa` | `Umpire.Vsa.dll` (`netstandard2.0`) | Umpire.Vsa (`src/packs/Vsa/Kernel/`, with no views): each VSA layer base and `VsaKernel`. The JS commands of the JsInterop plugin (`src/packs/Vsa/Plugins/JsInterop/Commands/`, without `JsCommandHandler.cs`) | `Umpire` |
| `Umpire.Definition` | `Umpire.Definition.dll` (`netstandard2.0`) | Architecture, Check (with the queries in `Queries/` and the internal path helpers in `Paths/`), Kernels.Definition | `Umpire` |
| `Umpire.Vsa.Definition` | `Umpire.Vsa.Definition.dll` (`netstandard2.0`) | Umpire.Vsa.Definition (`src/packs/Vsa/Definition/`) | `Umpire.Definition`, `Umpire.Vsa` |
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
- `Umpire.Files.dll` (namespace `Umpire.IO`: `SafeFile`, `FileHash`; namespace `Umpire.Files`: `TextFile`) has two targets with one API. `SafeFile` and `FileHash` are internal, with an `InternalsVisibleTo` row for each user (`Umpire.Engine`). The VSA kernel has an internal copy of `SafeFile` (`src/packs/Vsa/Kernel/Infrastructure/SafeFile.cs`) for `JsonFileRepository`, so `Umpire.Vsa` does not reference `Umpire.Files`. The `netstandard2.0` build goes with the engine core into `analyzers/dotnet/cs/` of `Umpire.Engine`. The `net8.0` build goes into `tools/net8.0/` of `Umpire.Engine` and into the tool. The pack of `Umpire.Engine` takes each DLL of the entry output folders, so the DLL needs no own row in the pack. Only the `net8.0` build saves the facts (`UmpireSaveFacts`).
- `Umpire.Engine.dll` and `Umpire.Engine.Versions.dll` take the newer .NET APIs from the source-only package `Polyfill` (`Directory.Build.props`). The facts leave out the types of the package, as they leave out the types of a referenced DLL. The folder walk of the engine uses `Directory.EnumerateFiles` with `EnumerationOptions` from that package, so the engine has no `Microsoft.Extensions.FileSystemGlobbing.dll`. The engine has no polyfill folder of its own. The file hash comes from `FileHash` of `Umpire.Files`.

The core `Umpire` holds no pack and no definition code. The VSA kernel is in `Umpire.Vsa`, so an app with another pack and no web host gets no VSA code and no VSA rule. The definition code is check-time code, so it is in the two definition packages. The views and the VSA test bases stay in `Umpire.Web` and `Umpire.Testing`, so these two packages depend on `Umpire.Vsa`.

The VSA kernel uses internal members of the kernel and of the messages, as the runtime projects do (`InternalsVisibleTo` of `Umpire.Kernels` to `Umpire.Vsa`, for the composition and for the bus in `src/framework/Kernel/Messages/`). Thus `Umpire.dll` gives its internals to `Umpire.Vsa`. The source projects of the VSA kernel and of the VSA definition have the names `Umpire.Vsa` and `Umpire.Vsa.Definition`, and a solution cannot hold two projects with one name. Thus the bundle project of `Umpire.Vsa` is `src/packages/Vsa/Umpire.Vsa.Kernel.csproj`, and the bundle project of `Umpire.Vsa.Definition` is `src/packages/VsaDefinition/Umpire.Vsa.Definition.Bundle.csproj`. Each of the two sets `AssemblyName` and `PackageId` to the name of its package. The bundle map `src/packages/Umpire.Bundles.props` gives each bundle with its project file (`ProjectFile`), its source projects (`Parts`) and the bundles that it depends on (`DependsOn`). It is the one list of the bundles: the bundle projects, the source mode and the analyzer restore read it.

The package `Umpire` depends on `Umpire.Engine`, which holds the analyzer entry of the engine and each DLL that it loads in `analyzers/dotnet/cs/`. The entry is the only Umpire analyzer. The VSA rules select their pack by namespace (`VsaRule.PackNamespace`, `PackSelection` in the analyzer entry): with no code entry, a reference to the assembly `Umpire.Vsa` selects VSA.

Each bundle compiles the source files of its parts (`src/packages/Directory.Build.targets`), so a new file of a part is in the bundle with no change. `BundleSourceTests` makes sure that no source file is in two bundles. `_UmpireUseBundle=true` (private) makes the source mode (`src/packages/SourceMode/`) reference the bundle projects. Only the pack of `Umpire.Engine` sets it: a repository app built with it gives `UMP030001` for each framework block, because the check entries of those blocks are in the runtime DLLs. The package `Umpire.Engine` builds its rule engine so, because the engine loads the definition of an app and its `Definition` type must come from the same `Umpire.Definition.dll` as the definition of the app. The source build of the engine stays on the runtime projects, so it reads the fixtures of this repository. In one assembly, a `protected internal` member cannot be overridden as `protected`, so the bases of `Definition` and `Concept` use `protected` members and internal call methods.

## Target project map

This section gives the target of the project clean-up: each project, with its folder, its project file, its assembly, its target framework, its references and its package. The sections above give the tree as it is. A step that adds, renames, moves or removes a project uses this map, and it changes the sections above to the result of the step.

- In the tables "Libraries", "Framework" and "VSA pack", one project is one assembly and one package, and the three have one name.
- The column "Step" names the steps that make the folder, the project file and the references of the row true. Each package and each assembly name is true from E4a.
- A `ProjectReference` of a project is a dependency of its package. The column "References" gives only the Umpire projects.

```mermaid
flowchart BT
    Types["Umpire.Types"] --> Tags["Umpire.Tags"]
    Messages["Umpire.Messages"] --> Types
    Messages --> Config["Umpire.Config"]
    Core["Umpire"] --> Messages
    Api["Umpire.Definition"] --> Types
    Check["Umpire.Check"] --> Api
    KernelDefinition["Umpire.Kernels.Definition"] --> Api
    KernelDefinition --> Core
    Vsa["Umpire.Vsa"] --> Core
    VsaDefinition["Umpire.Vsa.Definition"] --> Vsa
    VsaDefinition --> KernelDefinition
```

The graph shows 10 of the projects, and for each one only the references that no other reference gives. The tables give each project and each direct reference.

### Libraries

A library has no pack and no kernel. Each one is a block with its own `.umpireconfig`.

| Project file | Assembly and package | Target | References | Step |
|---|---|---|---|---|
| `src/libraries/Tags/Umpire.Tags.csproj` | `Umpire.Tags` | `netstandard2.0` | None | C5 |
| `src/libraries/Types/Umpire.Types.csproj` | `Umpire.Types` | `netstandard2.0` | `Umpire.Tags` | C1, C5 |
| `src/libraries/Config/Umpire.Config.csproj` | `Umpire.Config` | `netstandard2.0` | None | C5 |
| `src/libraries/Messages/Umpire.Messages.csproj` | `Umpire.Messages` | `netstandard2.0` | `Umpire.Types`, `Umpire.Config` | C5 |

| Library | Content | Step |
|---|---|---|
| `Umpire.Tags` | The tags (`Tag`, `TagSet`) | C5 |
| `Umpire.Types` | The type operations | C1 |
| `Umpire.Types` | `TypeRef` | E4a |
| `Umpire.Types` | `TypeTag`, and the reference to `Umpire.Tags` (`TypeTag : Tag`) | C5 |
| `Umpire.Config` | The reader of `.umpireconfig` | C5 |
| `Umpire.Messages` | The message contracts and the bus, in one DLL | C5 |

`TypeTag` is in `Umpire.Types` from C5, because `Umpire.Tags` is a project only from C5.

### Framework

| Project file | Assembly and package | Target | References | Step |
|---|---|---|---|---|
| `src/framework/Kernel/Core/Umpire.csproj` | `Umpire` | `netstandard2.0` | `Umpire.Messages`, `Umpire.Types`, `Umpire.Config` | E1, E4a |
| `src/framework/Kernel/Definition/Umpire.Kernels.Definition.csproj` | `Umpire.Kernels.Definition` | `netstandard2.0` | `Umpire`, `Umpire.Definition` | E2a, E2b |
| `src/framework/Binding/Umpire.Binding.csproj` | `Umpire.Binding` | `netstandard2.0` | None | E1, E4a |
| `src/framework/Hosts/Console/Umpire.Console.csproj` | `Umpire.Console` | `net8.0` | `Umpire` | E4a |
| `src/framework/Hosts/Web/Umpire.Web.csproj` | `Umpire.Web` | `net9.0` | `Umpire` | E3, E4a |
| `src/architecture/Umpire.Definition.csproj` | `Umpire.Definition` | `netstandard2.0` | `Umpire.Tags`, `Umpire.Types` | E2b, E4a |
| `src/check/Umpire.Check.csproj` | `Umpire.Check` | `netstandard2.0` | `Umpire.Definition`, `Umpire.Config`, and `Umpire.Types` from C5a | E2a, E2c |

- The kernel block has two sibling projects: the runtime in `Core/` and the definitions in `Definition/`.
- The package `Umpire` holds the build files (`build/`), and it depends on the package `Umpire.Engine`.
- `Umpire.Web` holds only the web host, with `FrameworkReference Microsoft.AspNetCore.App` and no reference to `Umpire.Vsa`.
- `Umpire.Definition` is the definition API, with the API definition in `src/architecture/Definition/`. It references no runtime project.
- `Umpire.Kernels.Definition` holds `Definition<TKernel>`, the definitions of the framework blocks and the records `Core`, `Module` and `Pack`. `Definition<TKernel>` adds the record `Core`, so the two are in one project.
- `Umpire.Check` is the check logic, in its own DLL: the compiled form of a definition, the facts of a type (`ArchType`, `Relation`), the queries and the path helpers. The API gives it `InternalsVisibleTo`. The engine, the version check and the definition test base use it.

### VSA pack

| Project file | Assembly and package | Target | References | Step |
|---|---|---|---|---|
| `src/packs/Vsa/Kernel/Umpire.Vsa.csproj` | `Umpire.Vsa` | `netstandard2.0` | `Umpire` | A1 |
| `src/packs/Vsa/Definition/Umpire.Vsa.Definition.csproj` | `Umpire.Vsa.Definition` | `netstandard2.0` | `Umpire.Vsa`, `Umpire.Definition`, `Umpire.Kernels.Definition` | A1 |
| `src/packs/Vsa/Blazor/Umpire.Vsa.Blazor.csproj` | `Umpire.Vsa.Blazor` | `net8.0` | `Umpire.Vsa` | E3 |
| `src/packs/Vsa/Tests/Unit/Umpire.Testing.csproj` | `Umpire.Testing` | `net8.0` | `Umpire.Vsa`, `Umpire.Vsa.Definition`, `Umpire.Check` | E4a |

- The VSA kernel is one project. The definition project has the name `Umpire.Vsa.Definition`, so the kernel project has the name `Umpire.Vsa`.
- `Umpire.Vsa.Blazor` holds the views and all code of the JsInterop plugin. It references the packages `Microsoft.AspNetCore.Components` and `Microsoft.JSInterop`, with no `FrameworkReference`.
- `Umpire.Testing` also references `NUnit`, `NSubstitute` and `FrameworkReference Microsoft.AspNetCore.App`.

### Engine and tool

The projects of `src/engine/` and `src/tooling/` have the same folders, project files and assemblies as on the trunk. Only `Umpire.Cli` and `Umpire.Engine` are packages.

| Project file | Assembly | Target | References | Ships in |
|---|---|---|---|---|
| `src/engine/Engine.csproj` | `Umpire.Engine` | `netstandard2.0` | `Umpire.Vsa`, `Umpire.Vsa.Definition`, `Umpire.Definition`, `Umpire.Check`, `Umpire.Config`, `Umpire.Engine.Versions`, `Umpire.Files` | `Umpire.Engine` |
| `src/engine/Entries/Analyzer/Engine.Analyzer.csproj` | `Umpire.Engine.Analyzer` | `netstandard2.0` | `Umpire.Engine`, `Umpire.Vsa`, `Umpire.Definition` | `Umpire.Engine` |
| `src/engine/Entries/Console/Engine.Console.csproj` | `umpire-engine` | `net8.0` | `Umpire.Engine`, `Umpire.Console` | `Umpire.Engine` |
| `src/engine/Versions/Umpire.Engine.Versions.csproj` | `Umpire.Engine.Versions` | `netstandard2.0` | `Umpire`, `Umpire.Check`, `Umpire.Config`, `Umpire.Files` | `Umpire.Engine`, `Umpire.Cli` |
| `src/engine/Definition/Engine.Definition.csproj` | `Engine.Definition` | `net8.0` | `Umpire.Vsa.Definition` | No package |
| `packages/Engine/Umpire.Engine.csproj` | None | `netstandard2.0` | None | `Umpire.Engine` |
| `src/tooling/Umpire.Cli.csproj` | `Umpire.Cli` | `net8.0` | `Umpire.Vsa`, `Umpire.Console`, `Umpire.Engine.Versions`, `Umpire.Files` | `Umpire.Cli` |
| `src/tooling/Definition/Tool.Definition.csproj` | `Tool.Definition` | `net10.0` | `Umpire.Vsa.Definition` | No package |
| `src/tooling/Files/Umpire.Files.csproj` | `Umpire.Files` | `netstandard2.0`, `net8.0` | `Umpire` | `Umpire.Engine`, `Umpire.Cli` |

- `Umpire.Cli` is a package: the `umpire` tool. The tool bundles `Umpire.Files.dll`, and `Umpire.Files` is not a package.
- `packages/Engine/Umpire.Engine.csproj` is the project of the package `Umpire.Engine` (E4b). It has no library. It packs the console entry into `tools/net8.0/`, and the analyzer entry with each DLL that it loads into `analyzers/dotnet/cs/`.
- The 4 projects of `src/tooling/Templates/` are the content of the templates. They are not in this map.

### Project files of the trunk

| Target project file | File on the trunk | Step |
|---|---|---|
| `Kernel/Core/Umpire.csproj` | `Kernel/Umpire.Kernels.csproj` | E1 (folder), E4a (name) |
| `src/architecture/Umpire.Definition.csproj` | `Umpire.Architecture.csproj` | E4a |
| `src/framework/Binding/Umpire.Binding.csproj` | `Components/Binding/Umpire.Components.Binding.csproj` | E1 (folder), E4a (name) |
| `Hosts/Console/Umpire.Console.csproj` | `Umpire.Hosts.Console.csproj` | E4a |
| `Hosts/Web/Umpire.Web.csproj` | `Umpire.Hosts.Web.csproj` | E4a |
| `Tests/Unit/Umpire.Testing.csproj` | `Umpire.Vsa.Testing.Unit.csproj` | E4a |
| `packages/Engine/Umpire.Engine.csproj` | `src/packages/Engine/Umpire.Engine.csproj` | E4b |

No namespace changes with a project name. The assembly of a source project gets the name of its package in E4a (for example `Umpire.Kernels.dll` becomes `Umpire.dll`), so the `InternalsVisibleTo` items and the names of the facts files change in that step.

These projects of the trunk are not in the target:

| Project | Its code is in | Last step |
|---|---|---|
| `Umpire.Messages.Contracts.csproj` | `Umpire.Messages` | C5 |
| `Umpire.Vsa.Views.csproj` (`net9.0`) | `Umpire.Vsa.Blazor` | E3 |
| `Umpire.Vsa.Plugins.JsInterop.csproj` | `Umpire.Vsa.Blazor` | E3 |
| `Umpire.Vsa.Plugins.JsInterop.Contracts.csproj` | `Umpire.Vsa.Blazor` | E3 |
| Each bundle project of `src/packages/` | The project of its package | E4a |

A solution cannot hold two projects with one name. Thus, until E4a, a bundle project has another file name than the source project of its package, and it sets `AssemblyName` and `PackageId`:

| Package | Bundle project file | From |
|---|---|---|
| `Umpire.Vsa` | `src/packages/Vsa/Umpire.Vsa.Kernel.csproj` | The trunk |
| `Umpire.Vsa.Definition` | `src/packages/VsaDefinition/Umpire.Vsa.Definition.Bundle.csproj` | A1 |
| `Umpire.Vsa.Blazor` | `src/packages/VsaBlazor/Umpire.Vsa.Blazor.Bundle.csproj` | E3 |

### Package tree

Each package project is in `src/`, except the project of the package `Umpire.Engine`. The root folder `packages/` holds only the files that are not the source of one project (E4b):

```
packages/
├─ build/                    the build files of the package Umpire
│  ├─ Umpire.props, Umpire.Shared.props, Umpire.Codes.props
│  ├─ Umpire.After.targets, Umpire.Facts.targets
│  ├─ Polyfills~/
│  └─ Vsa/Umpire.Vsa.props   the build file of the package Umpire.Vsa
├─ Engine/                   the package Umpire.Engine
│  ├─ Umpire.Engine.csproj
│  └─ build/Umpire.Engine.props
└─ SourceMode/               the source mode of this repository
```

The target has no bundle map (`Umpire.Bundles.props`), no bundle project and no folder `src/packages/` (E4a, E4b).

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
| A rule question on plain data | `src/check/Queries/` |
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
├─ reflection: the facts of one type             ArchTypeOf
└─ ResolvedDefinition.Place, DecisionFor          kernel definition, Queries: PartOf, ResolvedDefinition
```

The queries (`src/check/Queries/`) take plain facts (a `SourceType` for each type: an `ArchType` with its tags and relations, and its source paths; and a `Lineage` for the base chains), so a tool with no DLL reader can ask the same questions. They use only the definition API and `Umpire.Utility`, so they ship in `Umpire.Definition.dll`. The engine and the definition test base (`src/packs/Vsa/Tests/Unit/` and the package `Umpire.Testing`) ask the same code, and a test project gets no engine module. `src/engine/Versions` (`Umpire.Engine.Versions`) has no pack reference. The engine app and the `umpire` tool bundle it for the version check.

The runtime references no definition code. The type helpers `LoadedTypes`, `ClosedBase`, `OpenGenerics`, `ConstraintTypeArguments` and `ServiceImplementation` are in the library `Umpire.Types` (`src/libraries/Types/`). Each one keeps its namespace. The check-time path helpers are internal types in `src/check/Paths/`, so they ship in `Umpire.Definition.dll`: `PathText`, `FolderWalk` and `IgnoredFolders` (namespace `Umpire.IO`: the one case rule and compare of the file system paths, the walk up, and the one folder policy), `CompilerNames` (namespace `Umpire.Utility`), and the State folder types `RootConfig`, `StateLayout`, `StatePaths` and `FactsPaths` (namespace `Umpire.Config`). The engine, the analyzer entry, the version check and the definition test base use them through `InternalsVisibleTo`. The runtime keeps only the `.umpireconfig` reader (`UmpireConfig`). In the engine definition, `Domain` (and so `Domain.Shared`) can use the definition code (`EngineLibraries`), and `Infrastructure` can use `KernelParts.Utility`. The definition API is portable and reads no DLL.

## Two kinds of type

| | Definition (data for the engine) | Runtime (logic) |
|---|---|---|
| Generic | `Definition`, `Definition<TKernel>`, `Concept`, `External`, `Host`, `Hosts`, the block kind records (`Umpire.Architecture.Blocks`: `Block`, `App`, `Definition`, `Kernel`, `Component`; `Umpire.Kernels.Blocks`: `Core`, `record Module : Component`, `Pack`), `MessagesComponent` | `App`, `AppHost`, `Kernel`, `Core`, `class Module`, `AppTypes` |
| VSA | `VsaDefinition`, `record Layer : Concept`, the VSA layers, the module kinds `record Feature : Module` and `record Plugin : Module`, `UmpireLibraries` | `VsaKernel` |

- The definition names a runtime class only by its `Type`, for example `rules.For<Module>(Depth.Self).HasTypes<Umpire.Kernels.Module>().Exactly(1)`. Where two types have the same name, write the full name of the runtime class, or use an alias, for example `using VsaKernel = Umpire.Vsa.VsaKernel;`.
- A class at the top of a block folder binds to the block part, for example the module class of a feature module binds to `Feature`.
- A runtime `Module` has `Name`, the public `Install(IServiceCollection, ModuleSettings)` and the protected `Configure(IServiceCollection)`. The kernel finds each one, sorts them by name (ordinal), and calls `Install`. A plugin module and a feature module have the same base class.

## How the kernel starts an app

```
AppBuilder<TApp>.WithHost(host).Run()    Umpire.Kernels: the entry gives a new host with its arguments
├─ start
│  ├─ AppHost.CreateServices()            open: plain, console or web
│  ├─ Composer.Compose(services)          fixed
│  │  ├─ Core.Install                     the core services
│  │  ├─ Kernel.Install                   Kernel.Configure (VsaKernel: the VSA layers)
│  │  ├─ Module.Install                   each module of WithModules, in ordinal order of name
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

- No VSA code in a host. Reason: the hosts read only the serializer and `IRequest`, so another architecture can use `WebHost` and `ConsoleHost` with its own converter (`Converter<TBase>`).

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
