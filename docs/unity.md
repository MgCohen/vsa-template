# Unity

The framework obeys the limits that Unity 6 gives, and a test checks each limit that the code can check. Where Unity must replace a part of the framework, the framework gives an extension point. The Unity parts themselves (IL2CPP, stripping, `link.xml`, the Unity host, the Unity build) are in the UPM package `vsa-unity`.

## Limits that the framework obeys

| Limit | Value | Set in | Test |
|---|---|---|---|
| Target of the portable projects | `netstandard2.0` only (one build for Unity, .NET apps, the engine and the compiler) | The `TargetFramework` of each project file | `PortableTargetTests` |
| APIs of the portable projects | `netstandard2.0` only | The compiler, on the `netstandard2.0` target | The build |
| `Microsoft.Extensions` on `netstandard2.0` | 8.0 | `Directory.Packages.props` | `PortableReferenceTests` |
| Roslyn of the analyzer entry | 4.10 at most | `src/engine/Entries/Analyzer/Engine.Analyzer.csproj` | `AnalyzerRoslynTests` |
| Target of the analyzer items | `netstandard2.0` | The `TargetFramework` of each project file | `AnalyzerRoslynTests` |
| Compiler assemblies of the analyzer items | SCI and `System.Reflection.Metadata` 8.0 at most, other references in the analyzer folder | `Directory.Packages.props` | `AnalyzerRoslynTests` |
| The analyzer entry loads and reads `.umpireconfig` in the Unity compiler | .NET 8, Roslyn 4.10, SCI 8.0 | The analyzer items | `AnalyzerLoadTests` |
| The engine runs on the .NET 8 of a Unity 6000.6 Editor | `net8.0`, `RollForward` `Major` | The `TargetFramework` of each project file | `Net8EngineTests` (`UMPIRE_NET8_DOTNET_ROOT`) |

The tests are in `tests/Framework.Tests/Unity/`. They read the built DLLs in `artifacts/bin/`, so `Framework.Tests` builds the `netstandard2.0` target of each portable project first. If you add a portable project (`TargetFramework` `netstandard2.0`), also add it to `PortableProjects.cs` and to the table "Layers that Unity can use".

The reasons for the limits:

- Unity 6 ships some `Microsoft.Extensions` DLLs at version 8.0, in `Editor/Data/BCLExtensions`. A higher version is a compile error in Unity (`CS1705`).
- Roslyn 4.10 is the compiler of Unity 6. A newer compiler also runs an analyzer for 4.10. An analyzer that references a newer Roslyn does not run in Unity (`CS9057`).
- The compiler of Unity 6 runs on .NET 8 and owns `System.Collections.Immutable` 8.0. An analyzer that references 9.0 does not load (`CS8032`), and a copy of 9.0 in the analyzer folder breaks the analyzer API. So the analyzer entry of the engine uses SCI 8.0, and it takes the copy of the compiler (see "The analyzer entry in the compiler" in `docs/architecture-rules.md`).
- The framework has no C# language limit. Unity does not compile the framework source: it gets the DLLs. The compiler refuses each feature that needs runtime support that `netstandard2.0` does not have, for example default interface methods. Unity compiles only the code in `Assets/`, with C# 9, and `vsa-unity` owns the rules for that code.

## Extension points

| Unity replaces | Extension point | Doc |
|---|---|---|
| The type source of the modules | `WithModules(provider)` of the builder (`IModuleProvider`, `FixedModules`, `ModuleScan.In`), `new AppTypes(provider)` | `docs/composition.md` |
| The host | `UnityHost : AppHost` with `Configure`. The shell gives it to `App<VsaKernel>.Run` | `docs/composition.md` |
| The lifecycle | The shell calls `AppBuilder<GameApp>.WithHost(new UnityHost(args)).Run()`, keeps the app and calls `app.Stop()`. It owns the frame loop | `docs/composition.md` |
| The host arguments | The base host reads only `--Key=Value` and `--Key value` of `args` into `HostArguments`, and it ignores other arguments (for example `-batchmode` or the player path). `UnityHost.Arguments(args)` can give other values | `docs/composition.md` |
| The container | `new Composer(kernel, types, arguments, settings).Compose(services)`, or a bridge in `UnityHost.Start(services, stop)` | `docs/composition.md` |
| The presenter scopes | The shell or the page makes a scope and keeps it; vsa-unity sets its `ScopeContext` to the main thread | `docs/presenter-events.md` |
| Objects that the container cannot make, and objects to bind to the app scope | `Umpire.Binding`: `IFactory<T>`, `services.AddFactory`, `IBinder`, `LocalHost.AppScope` | "Factories and the binder" in `docs/composition.md` |
| The logger | An `ILoggerFactory` in `UnityHost.Configure`. The default is the null logger of `Microsoft.Extensions.Logging.Abstractions` | `docs/composition.md` |
| The module settings | `WithSettings(providers)` of the builder: a provider in front of the default, for example one with no reflection | `docs/composition.md` |
| The source folders | `UmpireExcludedFolders`, `umpire.check.folder_aliases`, `config.FolderAliases`. `Assets/<App>/` binds as the block root | `docs/architecture-engine.md` |

## Vendored DLLs

Unity cannot restore NuGet packages. Each release has the archive `umpire-<version>.zip` on its GitHub release, with the `netstandard2.0` runtime, the analyzer entry of the engine with each DLL that it loads, and the engine (see "Release archive" in `docs/consumers.md`). vsa-unity copies the DLLs from it into its package. The Umpire part is `Umpire.dll` (the core) and `Umpire.Vsa.dll` (the VSA kernel); the other DLLs are their third-party dependencies.

## Unity app build

The Umpire packages have no Unity build steps. The UPM package `vsa-unity` gives the Unity parts: the copy of the module DLLs to `Assets/Plugins/VSA/` and the .NET tests of the module sources in `Assets/` (MgCohen/vsa-unity#8). vsa-unity sets `UmpireExcludedFolders` (for example `Assets`), so that the build files of the package `Umpire` do not compile `Assets/`.

Each Umpire analyzer rule has the defaults of its values on its class, and a disabled rule is off on its class. The analyzers read the values of the block from `.umpireconfig`, which the compiler gets as an additional file. The Unity package must give that file to the Unity compiler as an additional file. Else the analyzers use the defaults. If a value is not valid, the analyzer reports `UMP010001`.

The analyzer entry of the engine needs the engine core, the bundles and the third-party DLLs of the engine. The compiler loads a dependency of an analyzer only if that file is an analyzer item. Roslyn finds a dependency first in the folder of the analyzer. In another folder, it takes the first registered path with the same name and version, also a deleted one. So `Umpire.Engine` holds each DLL of the entry in `analyzers/dotnet/cs/`, and a host that loads the analyzer itself gives each DLL of that folder as an analyzer item. If a DLL does not load, the build gives `UMP010003`. A Unity host that vendors the archive gets the folder `analyzers/dotnet/cs/`.

## Architecture check

Unity gives the analyzer no MSBuild property and no project file. The check works with `.umpireconfig` and the assembly name only.

```text
Unity compile of each assembly
└─ analyzer entry: search up from the source folders → nearest .umpireconfig
   └─ writes State/Facts/<Assembly>.facts.json      (no TFM suffix)

After each reload, the Unity Editor (vsa-unity) runs:
dotnet umpire-engine.dll jobs build --bin Library/ScriptAssemblies --block .
├─ writes State/Definitions/<FullTypeName>.definition.json
└─ checks all types from State/
```

- Put `.umpireconfig` at the root of the Unity project, not in `ProjectSettings/`. The default `umpire.paths.state` (`State`) then gives `<project>/State/`.
- The engine runs on the .NET 8 of the Unity Editor. The release archive holds it in `engine/net8.0/`.
- Keep `State/` in git.

| Topic | Rule |
|---|---|
| `--project` | Optional. With no `--project`, the block search starts at `--block` |
| Projects of the block | From `State/Facts/`. With facts files, the IDE `.csproj` files give no `UMP030305` or `UMP030306` |
| `Definition/` with an asmdef | Valid if a facts file has its root in `Definition/`: no `UMP030308` |
| Definition DLL | In `Library/ScriptAssemblies`, so `--bin` has it. No `--definitions` |
| Unity packages | No facts file: `Library/` and `Packages/` are ignored folders |

## Build output

An Umpire app writes all build output to `artifacts/` in the app folder: `umpire new app` and `umpire init` write `UseArtifactsOutput` and `ArtifactsPath` in its `Directory.Build.props`. The Umpire packages do not set the output folder. A folder whose name ends with `~` is not source: the rule engine and `umpire init` do not read it.

| Need | Do this in `Directory.Build.props` |
|------|-------------------------------------|
| Another output folder | Set `ArtifactsPath` to that folder |
| Output next to each project (`bin/`, `obj/`) | Set `UseArtifactsOutput` to `false` |

The .NET SDK reads these two properties only before its own props: from `Directory.Build.props` or from the command line. A value in a project file gives `NETSDK1199`.

## Layers that Unity can use

| Layer | Package | Unity |
|---|---|---|
| Domain | `Umpire.Vsa` (`Domain/`) | Yes |
| Contracts (`IMessage`, `Envelope`, `Result`) | `Umpire.Messages.Contracts` | Yes |
| Handler pipeline | `Umpire.Kernels` (namespace `Umpire.Messages.Handlers`) | Yes |
| Contracts and handlers, commands and events | `Umpire.Vsa` (`Commands/`, `Events/`) | Yes |
| Infrastructure | `Umpire.Vsa` (`Infrastructure/`) | Yes |
| Kernel (`App`, `AppHost`, `Module`) | `Umpire.Kernels` | Yes |
| The `.umpireconfig` reader | `Umpire.Config` (its own TOML reader, no package dependency) | Yes. `Get<T>` binds the settings with reflection on the public properties |
| Kernel top | `Umpire.Vsa` (`VsaKernel.cs`) | Yes, without presenters. `VsaKernel` is here |
| Contracts, requests | `Umpire.Messages.Contracts` (core) | Yes. `IRequest` declares no `Group` and no `Name`, because `netstandard2.0` has no static abstract member. A request can declare them as static members, and the converter reads them by reflection |
| Handlers, requests | `Umpire.Vsa` (`Requests/`) | Yes |
| Presenters | `Umpire.Vsa` (`Presenters/`) | Yes |
| Architecture definition | `Umpire.Architecture`, `Umpire.Check`, `Umpire.Kernels.Definition`, `Umpire.Vsa.Definition` | Only for a definition: no runtime type names them. The packages `Umpire.Definition` and `Umpire.Vsa.Definition` hold them |
| The core: the kernel, the config reader and the messages, in one DLL | `Umpire` (`src/packages/Umpire/`) | Yes. Unity vendors this DLL, not the projects above |
| The VSA kernel: each VSA layer above except the views, in one DLL | `Umpire.Vsa` (`src/packages/Vsa/Umpire.Vsa.Kernel.csproj`) | Yes. Unity vendors this DLL, not the projects above |
| Host; Views | ASP.NET Core packages | No: ASP.NET Core |

## Rules for the netstandard2.0 target

The bundles `Umpire`, `Umpire.Vsa`, `Umpire.Definition`, `Umpire.Vsa.Definition` and `Umpire.Binding` and eleven framework projects target only `netstandard2.0`: Umpire.Architecture, Umpire.Check, Umpire.Components.Binding, Umpire.Config, Umpire.Kernels, Umpire.Kernels.Definition, Umpire.Messages.Contracts, Umpire.Types, Umpire.Vsa, Umpire.Vsa.Definition and Umpire.Vsa.Plugins.JsInterop.Contracts (`tests/Framework.Tests/Unity/PortableProjects.cs`). Each project file states its own target framework. They have one build for Unity, for .NET apps, for the engine and for the compiler: the engine loads the definition of an app, and a record of a `net8.0` build and of a `netstandard2.0` build have different methods (#301). A module defines a request, a command, an event or a presenter one time, and the same code works on all hosts. Only the transports (Umpire.Hosts.Web, Umpire.Vsa.Views) need ASP.NET Core. The target of each other package is in "Runtime targets" in `docs/requirements.md`.

- In these projects, use only APIs of `netstandard2.0` and the 8.0 `Microsoft.Extensions` packages.
- Do not use default interface methods, `Index` or `Range`: `netstandard2.0` does not support them.
- Do not add a `net8.0` target or `#if NET` code to them. Put .NET-only code in a .NET-only DLL, for example SIGTERM in the console and web hosts.
- The .NET-only DLLs and the engine get the 8.0 `Microsoft.Extensions` packages through `Umpire.dll`, unless they reference a newer version directly.

The portable projects target `netstandard2.0`, and not `netstandard2.1`, because the engine will run in the compiler as an analyzer. An analyzer must target `netstandard2.0`: the .NET Framework compiler of Visual Studio cannot load `netstandard2.1`. Unity loads `netstandard2.0` libraries.

- On `netstandard2.0`, the 8.0 `Microsoft.Extensions` packages depend on more packages, for example `Microsoft.Bcl.AsyncInterfaces`, `System.Memory`, `System.Buffers` and `System.Threading.Tasks.Extensions`. The portable projects add no direct reference to them.

- The archive holds each DLL of the runtime, also a DLL that Unity ships. vsa-unity does not copy a DLL that Unity ships: a second copy is a compile error. The manifest gives the version of each DLL.
- `netstandard2.0` does not have `IsExternalInit`. The layers compile `src/packages/Umpire/build/Polyfills~/` for that target (the name ends with `~`, so the engine does not count the file as a source of the block). The polyfill is internal, so each Unity assembly with a record has its own copy. The package `Umpire` also gives the polyfill to each `netstandard2.0` and `netstandard2.1` project of an app. A project with its own `IsExternalInit` sets `UmpireIsExternalInitPolyfill` to `false`.
- `AppTypes` finds the modules in the loaded assemblies, so a Unity app gives no modules. The Unity shell runs the builder chain and calls `app.Stop()`, and an app with its own container calls the `Composer` (`docs/composition.md`).

The Umpire DLLs reference only these `Microsoft.Extensions` DLLs:

| DLL | Version | Why |
|---|---|---|
| `Microsoft.Extensions.DependencyInjection` | 8.0 | The container |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 8.0 | `IServiceCollection` and `IServiceProvider` |
| `Microsoft.Extensions.Logging.Abstractions` | 8.0 | `ILogger`. Unity ships it |

The Umpire DLLs do not reference `Microsoft.Extensions.Configuration`, `Logging`, `Options`, `Primitives` or `Hosting` (`KernelReflectionTests`, `ArchiveTests`).

## Scopes in Unity: items for vsa-unity

`LocalHost` keeps one scope from `Run` to the stop and joins it to the router (`docs/presenter-events.md`, "Scopes"). No test of this repository runs these cases in a Unity player. vsa-unity examines each one.

| Item | What can occur | What vsa-unity examines |
|---|---|---|
| The thread of `Run` | `LocalHost.Start` keeps `SynchronizationContext.Current`. If `Run` is not on the main thread, each publish runs on the thread of its caller | Call `Run` on the main thread, and add a test that a publish from a worker thread runs on the main thread |
| `Stop` on the main thread | The stop cancels a send that waits for its post to the main thread. It still waits for a send that started. If that send then waits for the main thread (an `await` with no `ConfigureAwait(false)`), the stop and the send wait for each other | A test with a send in progress at the exit of Play Mode |
| A blocking wait on a send | `SendAsync(...).GetAwaiter().GetResult()` blocks the thread of the caller until the task completes. On the main thread the send runs at once. From a worker thread the wait lasts until the next frame | Use `await SendAsync` from a worker thread |
| A scope with no context | The router runs the pipeline of a scope with no context on the thread pool (`Task.Run`). WebGL has no thread pool | A WebGL player with two scopes, or always a context in each joined scope |
| A delay of one frame | A run from the router to the main thread starts on the next frame of `UnitySynchronizationContext` | Accept, or measure in a player |
| More than one scope | One `LocalHost` gives one joined scope, so the router has no other scope to reach. A Unity app with more clients (for example one scope for each window) joins each scope with `JoinRouter()` | The scope design of vsa-unity |
| The exit of Play Mode | If the app does not stop, its scope stays joined and its presenters stay alive | The stop of the app at the exit of Play Mode and at a domain reload |

## Other items for vsa-unity

| Item | What can occur | What vsa-unity examines |
|---|---|---|
| A handler call with a struct type argument | The pipeline closes one handler call for each pair of message and response at run time with `MakeGenericType` (`HandleCalls`). Each event closes it over `Unit`, a struct, and an `ICommand<int>` command closes it over `int`. On an IL2CPP player, a call with a struct type argument can fail. Accepted for now | A player with an event and an `ICommand<int>` command, before a Unity release |
| The settings of a module | `UmpireConfigSettings` binds the settings of a module with reflection on the public setters (#388). Under IL2CPP stripping, a removed setter is skipped with no error | A player build with module settings, at the next consumer update |
| The archive paths | The release archive has the folders `runtime/netstandard2.0/` and `definition/netstandard2.0/` (`docs/consumers.md`) | The paths that vsa-unity reads |

## Non-goals

- No IL2CPP, stripping, `link.xml` or Unity reflection design in this repository. Reason: `vsa-unity` owns the Unity build, and it can test these limits in a Unity player.
