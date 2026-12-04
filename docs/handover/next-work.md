# Next work: the unified engine

This plan replaced brief D. It follows the decisions in `open-questions.md`, sections "Answers" and "Check system topology". The target is on the page "Check System Topology" (https://claude.ai/artifact/GQkEAJ48rdzvsDjPtXfBgf).

Base: `main`. Small PRs, one reviewer subagent for each diff. The user decides each merge of a PR about rules, analyzers or the public API. The PRs of the history are in the git log. This file keeps only the state, the open work and the review list.

## State on 2026-11-28

| Phase | State |
|---|---|
| 0 Spike | Done. The Visual Studio test waits for the computer of the user |
| 1 Runtime base | Done: `netstandard2.0`, `LocalHost` and `Send`, own TOML reader, no default interface methods, `Utility/` and `Paths/` |
| 2 Packages | Done: `Umpire`, `Umpire.Vsa`, `Umpire.Definition`, `Umpire.Vsa.Definition`, `Umpire.Engine`; no SDK; lowest targets |
| Test speed | Done: two test sets, one shared feed. Full set about 3.6 min (warm feed), inner loop 35 to 55 s plus the build. See `docs/testing.md` |
| 3 Engine | Done: `EngineApp : App<VsaKernel>`, jobs and operations, the engine core on `netstandard2.0`, the check model and all analyzers in the engine (#401, #403, #404, #405) |
| 4 Switch | Done: the build checks on the model path (#406). The engine reads reference folder DLLs with `MetadataLoadContext`. ArchUnitNET, `TypeFactSource` and the Rules operation are gone (#412) |
| 5 Consumers of the engine | Done: `VsaUnitTest` on a `LocalHost` (#407). The `umpire` tool is a VSA app and a checked block in `src/tooling/` (#413). In-block types of `Umpire.*` are checked (#417). The analyzer entry passes the check, and the engine domain does no file I/O (#419) |
| Host model (sibling session) | Done: #408 (decisions), #414 (hub steps), #415 (`Operation` and one converter of the kernel), #416 (`AppInstance Run(AppHost)`), #420 (the bus in the kernel). One app has one host in each process (2026-11-28) |
| Unification pass | Done: one review of the two streams together (#422) |
| App builder | Done (branch `claude/app-builder`, on `claude/unified-bus`): `AppBuilder<TApp>`, the `Composer`, `ICompositionStep`, `NoSettings`. `AppInstance`, the run generations and the modules and settings on `AppHost` are gone. The consumer repos and vsa-unity change their `Program.cs` and their hosts at the next release |
| Test cleanup (V37) | Done (branch `claude/test-cleanup`): the path bugs of the #386 review, the guide `docs/testing.md`, the TRX times and `scripts/testtimes/`, the slow classes run at the same time, the Parity compiles in one MSBuild process for each pass |
| Notifications between processes | Research done (#421, `docs/research/`). Plan page https://claude.ai/artifact/8fizoRmT8LnidQYmGDkN6U. 7 questions wait for the user |
| 6 Release | Not started: needs the computer of the user. The consumer repos and the vsa-unity package need updates before the next release |

## The current model

- An app class names only its kernel: `MyApp : App<TKernel>`. The entry gives the host and holds the chain of the builder: `return await AppBuilder<MyApp>.WithHost(new WebHost(args)).Run();`. `Run()` is the one terminal method, and it returns the running app. One app object has one run, and the host knows no modules and no settings (`WithModules`, `WithSettings`).
- Each host converts its input to an `Operation`. The kernel registers one `IOperationConverter` (VSA: `RequestConverter`), and each message goes through the hub of the kernel.
- The engine: `EngineApp : App<VsaKernel>`. The console entry runs it on `EngineConsoleHost`, the analyzer entry on `CompileHost` (a `LocalHost`, with `WithModules(new FixedModules(CompileHost.Modules()))` and `WithSettings(new NoSettings())`).
- The tool: `UmpireTool : App<VsaKernel>` on `ToolHost` (a `ConsoleHost` with its own converter for the positional command line), with `WithModules(ToolModules.All())` and `WithSettings(new NoSettings())`.
- Unit tests: `VsaUnitTest` runs `UnitTestApp<VsaKernel>` on `UnitTestHost` (a `LocalHost`) and sends each request with `host.SendAsync`.

## Next

1. Phase 6: a preview release, then the consumer updates on the computer of the user.
2. K5 (#344) with P11, then K6.

## End review

Uncertain points of the work. The user reviews them at the end of the plan, not during the work. "Solved" marks a point that the code now answers.

**Host model and entries**
- Solved (unification pass): the sibling design ("App and host split") and the "Entry design" of this plan (`EngineApp<THost>`) are one model now: the app names only its kernel, and the entry gives the host to `Run`.
- A host can replace the converter of the kernel: `EngineConsoleHost` exposes only the `JobRequest` types, and `ToolHost` reads the positional command line. Open question in the unification PR: is a host converter permitted, or only a filter on the converter of the kernel?
- Two ideas have the name "operation": `Operation` (the message of a host, Umpire.Kernels) and an engine operation (`JobOperation<TResult>`). "LocalHost channel" (2026-11-26) says: wait for the conflict. `docs/vocabulary.md` has both rows.
- The typed `Send` (VSA, `LocalRequests`) and the untyped `Send` (core, `LocalHostApps`) have the same name. The caller gets the typed one only when it imports both namespaces.
- The sync `Send` blocks on the task, so it can deadlock on a thread with a `SynchronizationContext` (for example the Unity main thread). The docs say to use `SendAsync` there.
- `LocalHost` is not sealed, so a custom or test host also gets `Send`.
- On Ctrl+C or SIGTERM, `ConsoleHost` requests the stop with exit code 0. Solved for the tool (#413: a `CancelsOnSignal` request gives the exit code of its child). The engine console still gives 0.
- The VSA `Host` has no rule for `MessagesParts.Contracts`, so a custom host that reads `Result<T>` can get `UMP020101`. The engine `Entries` have the rule. Waits for K5.
- `Run(params AppHost[])` (more than one host at a time) and the platform facts wait in #409.

**Engine**
- Each job has its own report type (`BuildJobReport`, `CheckJobReport`, `CompileJobReport`), because `UMP020302` needs the response in the slice of its handler. The two job handlers repeat the same check sequence (about 50 lines), because `Slices/Shared/` cannot send the commands of other modules.
- The plugin from `Steps` is named `Operations`, not `Jobs`: a feature `Jobs` and a plugin `Jobs` give two module classes with one name.
- `--stage Build` is removed. A call with no job word gives `UMP030401` with the fix. vsa-unity may call the engine with the old form.
- `IFactSource<TQuery, TFacts>` has two type parameters. Some file reads stay outside Facts (`TargetRuntime`, `DefinitionFolder`, the Changes hashes, `EntryFiles`).
- `jobs check --model true` gives exit code 1 only for an error. It still needs `--project` and `--bin`.
- `ArchitectureTest` needs the queries. They are in the kernel definition (`src/framework/Kernel/Definition/Queries/`), so the test base gets them from `Umpire.Definition`.
- `AppLoader` stays in the console entry, because `AssemblyLoadContext` has no `netstandard2.0` API.
- The analyzer entry gets its codes from the compile job at the stage `Load`. The first composition of the app happens when the compiler first reads `SupportedDiagnostics`.
- Solved (unification pass): the message of `UMP010003` names the analyzer folder of `Umpire.Engine`, not `Umpire.Config`.
- `MetadataLoadContext` is pinned to 8.0.1 for `netstandard2.0`. A restore target for the analyzer entry can race in a parallel build of a fresh clone.
- The analyzer items leave out the `System.*` DLLs. On the .NET Framework compiler (Visual Studio, `msbuild.exe`), some may be missing. Not tested.

**Model path (#406, #412)**
- The analyzer of a build compile saves only and reports no type finding; the build job reports all. An editor compile checks types with the state of the last build in `State/` of the root config. Debug and Release share one facts file, so the last build writes over it.
- A multi-target root checks in each inner build, so a finding of two targets is in the build output one time for each inner build.
- ExportModel reads the facts of an app DLL only if it has no facts file and `deps.json` does not list it as a project. A project with no facts file gives `UMP030802`.
- The DLL facts follow the IL: a `nameof`, a constant or an enum value is not a use. K3 says that they are a use. Open.
- If a reference DLL does not resolve, a type keeps only the name of its direct base. vsa-unity can add the folder of the Unity DLLs to `umpire.check.references`.
- The hash of a file comes from the PDB, only for SHA-256. Not tested with a Unity PDB.
- `Path.GetFullPath` in `BlockPath`, `BinDll`, and `PartOf` uses the current folder of the process for a relative path.

**Packages (#391 to #400)**
- In package mode, the check gets the pack definition from the engine folder (`tools/net8.0/`), not from a NuGet restore.
- Definition code in an app project fails to compile with CS0246. Is a guided finding necessary again?
- Each Umpire project gets the analyzer entry (`Umpire` depends on `Umpire.Engine`).
- A pack kernel with its own packages needs a manual `ProjectReference` in the root project.
- The target `_UmpireRestoreAddedReferences` runs a restore inside the build, an unusual pattern for IDEs.
- The source mode is selected by a regular expression on the text of the project file.
- `init` does nothing if `Directory.Build.props` exists.
- `Umpire.dll` gives its internals to `Umpire.Vsa`. The list may not be complete.
- `Umpire.Web` is `net9.0` (`MapStaticAssets`). Support for .NET 8 and 9 ended on 2026-11-10, so "lowest supported" may now mean `net10.0`.
- vsa-unity must change its archive paths to `runtime/netstandard2.0/` and `definition/netstandard2.0/`.

**Tool and tests**
- Solved (#413): the tool is a VSA app and a checked block. Its tests run `UmpireTool` in the test process on a `LocalHost`.
- `CommandOption.Required` only changes the usage text. Each handler checks its required options.
- The handlers still throw `UmpireException`. `ToolHandler<,>` and `ToolConverter` change it into an `Error`.
- Test cleanup: `PartOf.InInnerBlock` and `BlockPath.IsUnder` now compare paths with the case rule of the platform (`RelativePath.Comparison`), as `RelativePath.Of` does. On Linux, a folder with another case is not in the inner block. The folder names of the parts still match with no case.
- Test cleanup: the Parity cases and the slow classes of Rules.Tests run at the same time. A failed Parity case shows the build output of all projects of one pass.
- `VsaUnitTest` composes the full app with `ScannedModules` for each test. A request runs in the scope of `LocalHost`, so a test reads only singletons after `Handle`. `UnitTestApp<TKernel>` has an open kernel, so the engine does not count it as a check entry.

## Later

- Use one `TypeName` record in the engine (`Facts.Domain.Shared` and `Umpire.CheckModel` have one each).
- K5 (#344), with P11 (the scope of a rule).
- The typed channel of `LocalHost` (`IMessage<TResponse>`). `LocalRequests` gives a typed `Send` for VSA now.
- Own checks of an app (option C, maybe B).
- #380: a handler returns `Task<T>`.
- A check at start that each handler has a call, and a call that names its own handler base (#382 review).
- The Visual Studio test of the spike (needs the computer of the user).
- The test audit of 2026-11-27 (change 4): about 275 tests repeat one check with many inputs or repeat another test. A merge makes the set smaller, not faster.
- vsa-unity, before a Unity release: the pipeline closes each handler call at run time with `MakeGenericType` (#382). A call with a struct type argument can fail on an IL2CPP player. Test a player with an `ICommand<int>` command.
- vsa-unity, at the next consumer update: `UmpireConfig` binds module settings with reflection (#388). Under IL2CPP stripping, a removed setter is skipped with no error.

## Limits

- Do not change the VSA rule lines before K5.
- Measure only, do not change: the size of a facts file (about 7 KB for each type).
- An `External` binds only a type with its source outside the block folder. A type with its source in the block binds by its folder. The kernel bodies of `Umpire.dll` and `Umpire.Vsa.dll` bind by their PDB path.
- The placement does not count a folder whose name starts with `.` or ends with `~`.
