# Research: the start cost of a CLI call

Status: research, 2026-11-28. No code change. The measurement code was throwaway and is not in the repository.

## Summary

| Call | Wall time (median) | Of this, one-time start | A second request in the same process |
|---|---|---|---|
| A .NET "hello world" (`net8.0`, roll forward to .NET 10) | 19 ms | 19 ms | not applicable |
| `umpire --version` (the tool, `ToolHost`) | 147 ms | about 146 ms | 0.7 ms |
| `umpire-engine` with no job word (no app run, `UMP030401`) | 130 ms | not split | not applicable |
| `umpire-engine jobs build` on paths that do not exist (each operation fails fast) | 290 ms | about 270 ms | 19 ms |
| `umpire-engine jobs build` on Notes, no input changed (`UMP030201`, a past measurement: that code is removed) | 285 ms | about 270 ms | not measured |
| `umpire-engine jobs build` on Notes, full check | 1 200 ms | about 270 ms | not measured |
| Notes on a host with `PingRequest` (in-process harness) | about 150 ms | about 149 ms | 0.9 ms |

The result:

- A CLI call costs about 130 to 150 ms before its first request completes. The work of the request is below 1 ms.
- The .NET runtime itself costs about 20 ms. The other 110 to 130 ms is Umpire start: the type scan, `Compose`, the service provider and the JIT of the first send.
- The largest single part is the first send (40 to 150 ms). It is mostly JIT: the route of the message, the handler call, and the dependency injection of the first resolve.

## Machine

| Item | Value |
|---|---|
| CPU | Intel Xeon @ 2.30 GHz, 4 cores (`nproc` = 4) |
| Memory | 15 GB |
| OS | Linux 6.18 (cloud container) |
| SDK and runtime | SDK 10.0.115, only the runtime `Microsoft.NETCore.App 10.0.15` |
| Build | `Release`, source mode (the runtime projects, not the bundles) |

The tool and the engine console target `net8.0` with `RollForward` `Major`. This machine has only .NET 10, so each run rolls forward to .NET 10.

## Method

| Step | How |
|---|---|
| Wall time | A shell loop: one warm-up run, then 15 runs, `date +%s%N` before and after. The table gives the median |
| Split | A throwaway console harness (`net10.0`). It references the DLLs of the output folder of each app. It does the same steps as `AppHost.Build`, with a `Stopwatch` around each step, then sends one request two times through `IMessageHub.SendAsync(object)` (or `OperationSends.SendAsync` for the engine). 9 runs, median of each step |
| JIT count | The same harness with an `EventListener` on the JIT keyword of the runtime (`MethodJittingStarted`) |

The split uses a plain `AppHost`, not `ToolHost` or `EngineConsoleHost`. Their own `Configure` work (for example `ToolCommands.Of(types.Declared())`) is not in the split. The sum of the split is near the wall time, so this difference is small.

## The split

Times in ms, median of 9 runs.

| Step | Code | Tool (fixed modules, as `ToolHost`) | Tool (scanned modules) | Engine (scanned) | Notes (scanned) |
|---|---|---|---|---|---|
| Runtime start to `Main` | the host process | 28 | 26 | 24 | 30 |
| Load the app assembly, make the app class | `new MyApp()` | 6 | 6 | 7 | 6 |
| Find the modules | `AppTypes.Modules` | 8 (5 modules) | 46 | 56 (10 modules) | 47 |
| The type scan | `Registered()`, `Declared()` | 31 | 7 | 8 | 6 |
| Compose | `AppHost.Compose` | 23 | 23 | 25 | 21 |
| Build the service provider | `BuildServiceProvider` | 10 | 10 | 9 | 8 |
| First request | `IMessageHub.SendAsync` | 50 | 51 | 149 (a job of 7 operations) | 38 |
| Second request | the same | 0.7 | 0.7 | 19 | 0.9 |
| Loaded assemblies at the end | | 41 | 46 | 58 | 49 |

Notes on the split:

- A fixed module list (`FixedModules`) does not remove the scan. It moves the load of the assemblies and the read of their types from `Modules` to `Registered()`. The net gain is about 13 ms (40 ms in place of 53 ms).
- The first send costs 40 to 50 ms for one request with no I/O. The JIT trace of `umpire --version` shows about 850 jitted methods in the process: about 235 in `Microsoft.Extensions` (dependency injection), 210 in `Umpire.Messages` (the pipeline), 150 in `Umpire.Kernels`, 90 in `System.Collections`.
- The engine job runs 7 operations, and each one has its own command route. So its first send is 149 ms, and a second send is still 19 ms (the real file work of the operations).

## Options

Each option with its measured or expected gain on `umpire --version` (147 ms).

| Option | Gain | Cost and limits | Measured |
|---|---|---|---|
| `TieredPGO` off (`System.Runtime.TieredPGO: false` in the runtime config, or `DOTNET_TieredPGO=0`) | about 17 ms (147 → 130) | One property in the project file. Long runs can be a little slower. A CLI call is short | Yes |
| Tiered compilation off | Worse: 242 ms | Not an option | Yes |
| ReadyToRun (`PublishReadyToRun=true`) | None on this machine (149 ms) | The JIT trace shows the same methods jitted with and without R2R: the runtime did not use the precompiled code. The probable cause is that the code is compiled for .NET 8 and runs on .NET 10. Measure again on a machine with the .NET 8 runtime, or with a `net10.0` build. R2R also makes the DLLs about 2.7 times larger, and the packages must be per runtime identifier, or the R2R code is lost | Yes, the cause is not confirmed |
| Fixed module list for each app | about 13 ms | The tool already does this. For an app, the scan finds new modules by itself, which is a core rule. Keep the scan for apps | Yes |
| Bundles in place of the runtime projects (package mode) | Expected: some ms | A consumer already gets the bundles (`Umpire.dll`, `Umpire.Vsa.dll`), so it loads fewer assemblies than the source-mode build that this research measured | No |
| Trimming | Expected: none | Trimming makes the output smaller. It does not change the JIT work. The reflection scan and `MakeGenericType` also need trim annotations | No |
| Native AOT | Expected: most of the 130 ms | Not possible now. `AppTypes` scans assemblies, the pipeline closes open generics at run time, and the converter builds binders by reflection. AOT needs all of this at compile time | No |
| A compile-time composition (a source generator writes the module list, the registrations and the routes) | Expected: most of the scan and of the route JIT, so perhaps 50 to 80 ms | Large work. It is also the first step to AOT and to Unity IL2CPP without `[AutoClose]` hints. It must give the same result as the run-time scan (a parity test, as for the check model) | No |
| A resident process (daemon or state owner) | Expected: the CLI call becomes about 20 to 30 ms (runtime start and one local IPC call) | The CLI is then a thin client of a process that is already composed. This is the same process as the "state owner" of `notifications.md`. It needs a start, a stop, a version check and a stale-process rule | No |

## Recommendation

1. Now: set `TieredPGO` off for the tool and the engine console. It is one line and gives about 12 %.
2. Measure ReadyToRun again on a .NET 8 runtime before a decision. If it works there, a per-RID tool package can be an option for the tool only.
3. Later: if the CLI must be fast (for example a game command line or an editor hook that runs many times), use a resident process. This is the same design as the state owner, so one piece of work gives both.
4. Do not start a source generator for speed alone. Start it if AOT or IL2CPP needs it.

## Open questions

| Question | Options | Opinion |
|---|---|---|
| What is the start budget of a CLI call? | 50 ms, 150 ms (now), no budget | The tool and the engine hook are fine at 150 to 300 ms. A command that a user or a game runs in a loop needs a resident process, not a faster start |
| Is ReadyToRun worth a per-RID package? | Yes for the tool only, no | Wait for a measurement on .NET 8 |
| Should `umpire-engine` with no job word skip the app? | Yes, no | It already runs no job, but it still takes 130 ms. Not important: only an old hook calls it |
