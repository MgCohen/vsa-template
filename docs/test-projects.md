# Test projects, fixtures and test helpers

This guide gives the place of each test, the fixtures in `tests/Fixtures/` and the helpers in `tests/Shared/`. The gates and the kinds of test are in `docs/testing.md`. The check groups are in `docs/checks.md`.

The tests use NUnit on Microsoft.Testing.Platform (the `test` entry of `global.json`). NUnit also runs in Unity (Unity Test Framework), and xUnit does not.

## Test projects

| Path                     | Put here                                                                  |
|--------------------------|---------------------------------------------------------------------------|
| `tests/Framework.Tests/` | Tests of one framework layer. One folder for each area, for example `Settings/`, `Host/` |
| `tests/Consumer.Tests/`  | Tests that pack the framework and build a copy of `tests/Fixtures/Notes` as a consumer |
| `tests/Cli/`             | Tests of the `umpire` tool and its templates                                 |
| `tests/Architecture.Tests/` | Tests of the rule engine core and the check model on DLL facts, on the fixture apps in `tests/Fixtures/Architecture/` |
| `tests/Bus.Tests/`       | Tests of the message bus, one class for each rule group of the design. Each test case has its own module and types in its own namespace. `TestBus.Start(modules, services, pipelines)` starts the app of the case on a `LocalHost`. Each app scans the whole `Bus.Tests` assembly, so a validator or a hook of `IMessage` or `object`, and each open `[AutoRegister]` type, go in a fixture project (`OpenProbes` for the open types, `MessageHooks` for a hook of `IMessage`) |
| `tests/Composition.Tests/` | Tests of `Compose`, the layer registrations and the console host, with no ASP.NET Core |
| `tests/Engine.Tests/`    | Tests of the rule engine app, in the test process, on `tests/Fixtures/Notes`. `Model/`: the tests of the check model. |
| `tests/Browser.Tests/`   | Tests that drive a real browser (Playwright, Chromium) on `tests/Fixtures/Notes` as a real web server (`NotesServer`, `NotesBrowser`). `[Category("Browser")]`. The browser install is in `docs/testing.md` |
| `tests/Release.Tests/`   | Tests of the release archive, on the local feed                          |
| `tests/Rules.Tests/`     | Tests of the code check through the analyzer entry (Roslyn analyzer test library) and of the formatting rules in a real build |
| `tests/Fixtures/`        | Small modules and apps that tests use. `Umpire.slnx` has only Notes and the tests of the pack `Ecs` of them |
| `tests/Shared/`          | Helpers: `Dotnet` (run the CLI), `LocalFeed` (pack), `Workspace` (consumer copy), `WebApp` (start a web app) |
| `tests/Apps/`            | Helpers of the in-process tests (`Tests.Apps`): `TestComposition` (compose an app on a host), `Compilations` (references for a Roslyn compilation). The consumer and release tests do not use it |

A new test project goes in `tests/<Name>.Tests/` (the project of the tool tests is `tests/Cli/Cli.Tests.csproj`). Then run `dotnet run solution.cs` to add it to `Umpire.slnx` (`docs/build.md`). Its project file has only its own references. `tests/Directory.Build.props` gives each project whose name ends with `.Tests` the NUnit settings: `OutputType` Exe, `EnableNUnitRunner`, the NUnit packages and `using NUnit.Framework`.

To run one project with the filter of the inner loop, give the filter of "Inner loop" in `docs/testing.md` to `dotnet test --project <folder>`.

## Fixtures

Each first folder in `tests/Fixtures/` is one block:

| Block | Contains |
|---|---|
| `Architecture/` | The fixture apps of `tests/Architecture.Tests` |
| `Blocks/` | The check entry cases of Engine.Tests: an app with an `AssemblyMetadata` block (`App/Lib/`), two pack blocks (`App/Packs/`), a definition project and a `.umpireconfig` block (`App/Tools/`) |
| `Built/` | The built fixtures |
| `Modules/` | The referenced modules of the framework, composition and rule tests |
| `Notes/` | A full web app with its own unit tests. Engine.Tests and Consumer.Tests use it |
| `TwoApps/`, `ShellApp/`, `OpenHost/` | Engine cases: a block with two apps, a launcher entry (`IAppEntry<TKernel>`) with a private app class and no empty constructor, and an app class with one more open type parameter (`OpenHostApp<THost>`) |
| `PackVariant/` | An app with its own pack variant `App/Packs/Ecs/` and the module kind `EcsFeature`. Engine.Tests and Architecture.Tests use it |
| `Spike/` | The ABC spike (#256): the blocks Alpha, Bravo and Charlie, each with its own `AssemblyMetadata` check entry, under one `UmpireBlock`. `SpikeDefinitionTests` and `SpikeRunTests` in Engine.Tests use it |

Two kinds of fixture have their own rules for the project files:

- **Referenced fixture:** a module that must build. A test project references it with `ProjectReference`, and it builds in source mode (`tests/Fixtures/Directory.Build.props`).
- **A fixture in `Built/`:** a test builds it from the packages of the local feed. The rule for this kind of test is in "Choose the kind of a test" in `docs/testing.md`. Write its projects in the consumer form (`<Project Sdk="Microsoft.NET.Sdk">` with a `PackageReference` to each Umpire package and no version: the `Workspace` writes the central versions). Use `Workspace.Create(folder)`, then `workspace.Dotnet("build")`.

## The local feed

`LocalFeed` packs all framework packages, with version `0.0.0-test`, one time for each hash of its inputs. The inputs are the files at the repository root and under `src/`, the pack arguments and the SDK version. The files are the files that git lists: tracked, untracked, and ignored outside the folders `artifacts`, `bin`, `obj`, `node_modules` and each folder whose name ends with `~`. A file in a folder `State` is not an input. The hash needs git: with no git, the tests stop with a message. If a file changes while the pack runs, the next run does not use that pack. The feed is in `<temp>/umpire/f-<hash>/feed/`, with its NuGet cache in `<temp>/umpire/f-<hash>/nuget/`. All test processes use the same feed. A lock file (`f-<hash>.lock`) makes parallel test processes wait for one pack. A `Workspace` and the Cli tests restore from that feed with the NuGet cache of the feed. A `Workspace` takes the other packages from the global packages folder that the restore of the repository fills, not from nuget.org, and the workspace itself is in a short temporary folder. On each first use, `LocalFeed` deletes the folders in `<temp>/umpire/` that no test used for two hours. If you add a packed input outside these folders, add it to the hash (`tests/Shared/FeedInputs.cs`).

## The helpers of `tests/Shared`

The table gives the members of `tests/Shared` (namespace `Tests.Shared`) that other test projects use. Keep these names stable.

| Member | Use |
|--------|-----|
| `Repo.Root`, `Repo.Path(params string[])`, `Repo.Configuration`, `Repo.SlashOf(relativeTo, path)` | The repository root, a path in it, the build configuration folder of the test (`debug` or `release`), and a relative path with `/` (the path library `PathText.SlashOf`) |
| `LocalFeed.Path`, `LocalFeed.NuGetCache`, `LocalFeed.Version`, `LocalFeed.Packages` | The feed folder (packs on first use of a new hash), the NuGet cache of the feed, `0.0.0-test`, the package ids. It packs each packable project under `LocalFeed.PackRoots` |
| `Workspace.Create(string copyFrom)` | Copies a folder to `Src` and writes `global.json` in `Src` (the block folder), and `nuget.config`, `Directory.Build.props` and `Directory.Packages.props` in `Root` |
| `workspace.Root`, `.Src`, `.Env`, `.Dotnet(params string[])`, `.Start(params string[])`, `.Dispose()` | Run dotnet in `Src` with the NuGet cache of the feed. `Dispose` deletes the workspace folder |
| `Dotnet.Run(workDir, env, params string[])`, `Dotnet.Start(...)`, `Dotnet.GlobalPackages` | Run the dotnet CLI without the MSBuild variables of the test host. `GlobalPackages` is the global NuGet packages folder (`NUGET_PACKAGES` or `~/.nuget/packages`) |
| `DotnetResult(Command, ExitCode, Output)`, `.Succeeded`, `.EnsureSuccess()` | The result of a run |
| `TempFolder.Create()`, `.Stable(name)`, `.Copy(from, to, skipFolder, keepTimes)`, `.Delete(path)` | Short temporary folders in `<temp>/umpire/`. Make each temporary folder of a test with `Create` or `Stable`. `Stable` gives the same empty folder for the same name and repository root in each run. `Copy` skips `bin`, `obj` and `artifacts` by default. `Delete` tries again for 1 s, then writes a message and continues |
| `TempScope.Create()`, `.Path`, `.Dispose()` | A temporary folder of `TempFolder.Create` that `Dispose` deletes: `using var temp = TempScope.Create();` |
| `WebApp.StartAsync(process, readyPath, ct)`, `WebApp.AnyPort`, `.Url`, `.Output`, `.DisposeAsync()` | A web app in a started dotnet process. Start it on `AnyPort` (port 0): `Url` is the address that the app logs. `StartAsync` returns when a GET of `readyPath` gives 200. The app must log an http "Now listening on:" line (log level Information for `Microsoft.Hosting.Lifetime`); with only https or other endpoints, `StartAsync` waits the full 3 min and fails. `DisposeAsync` stops the process tree |
| `FixtureLock.Take(fixture)` | A lock across test processes for one folder of `tests/Fixtures/`. The rule is in "FixtureLock" in `docs/testing.md` |
