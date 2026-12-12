# Build of this repository

This guide gives the build output, the solution file, the source mode and the rules for parallel sessions. The build and test commands of each gate are in `docs/testing.md`. The packages of a consumer app are in `docs/consumers.md`.

## Build output and the solution file

All build output goes to `artifacts/`, so no `bin/` or `obj/` folder is next to the code. Each block folder (`src/engine/`, `src/tooling/`, each app in `tests/Fixtures/`, `src/tooling/Templates/`) has its own `artifacts/`. The library projects and the test projects share `artifacts/` in the repository root. Git ignores `Umpire.slnx`. To make it, run `dotnet run solution.cs`. The script adds each `.csproj` in the repository, except `tests/Fixtures/`. It keeps `tests/Fixtures/Notes/` and `tests/Fixtures/PackVariant/App/Packs/Ecs/Tests/`, because they are tests of a consumer. After you add, move or remove a project, run the script again. Do not edit `Umpire.slnx` by hand. `dotnet run solution.cs -- pack <file> <folder>...` writes the pack solution of each project under the given folders (`tests/Shared/LocalFeed.cs` uses it with `src`). `publish.yml` writes its pack solution with a shell command.

`IsPackable` is `false` for each project in `src/framework/`, `src/packs/` and `src/architecture/` (root `Directory.Build.props`): only the bundle projects in `src/packages/`, the engine package and the tool are packages.

## Source mode

Inside this repository, the engine, the fixtures and the templates use source mode: the `Directory.Build.props` of each block imports `src/packages/SourceMode/Umpire.SourceMode.props`. Their project files have the consumer form, with `Version="$(UmpireVersion)"` (the version check does not read a version with a property). Each project of these folders uses source mode (`UmpireSourceMode`), except the fixtures with no Umpire package, which `tests/Fixtures/Directory.Build.props` names. `Umpire.SourceMode.props` imports `src/packages/Umpire/build/Umpire.props` by path, and `Umpire.SourceMode.targets` changes each Umpire `PackageReference` to the project references of its source projects, so the restore does not see it. `src/packages/SourceMode/Umpire.EngineAnalyzer.targets` has the one reference to the analyzer entry: `Umpire.SourceMode.targets` imports it for each source mode project, and the root `Directory.Build.targets` for each framework project. Each project of this repository gets the analyzer build of the entry (`UmpireAnalyzerBuild=true`, in the root `Directory.Build.props`): the entry and the engine core build on the bundles, in the output folder `<config>-analyzer`, with no analyzer and no check. The restore does not see that reference (`MSBuildIsRestoring`). The bundles get no analyzer (`UmpireNoAnalyzer`), because the analyzer builds on them. `_UmpireUseBundle=true` (private) references the bundle projects in place of the runtime projects: the package `Umpire.Engine` builds its engine so.

In this repository, `src/engine/`, `src/tooling/`, `tests/Fixtures/` and the templates set the block folder (`UmpireBlock`) for each app, because the repository has one `global.json`. In source mode, the check gets the definition of the pack from the build of `Umpire.Vsa.Definition` (`--definitions`).

The engine runs only on command in this repository: build with `-p:UmpireRunEngine=true` (`docs/checks.md`). The hook runs the engine of the source build (`src/engine/artifacts/bin/Engine.Console/<config>/`), and the console entry is the project that runs the check of the engine block (`UmpireEngine=true`). The engine checks itself with its own new output, and each other root project builds the engine first: a `ProjectReference` to `src/engine/Entries/Console/Engine.Console.csproj` with no assembly. The hook gives `--libraryroot` (the `src/` folder), so a framework DLL binds to its block by its library facts. The fixtures set `UmpireCheck=false`, because some break the rules on purpose.

## More than one session on one machine

If more than one agent works in this repository (for example in worktrees), obey these rules:

1. Set `MSBUILDDISABLENODEREUSE=1` in each shell. Without it, `dotnet test --no-build` ran the DLLs of another worktree in one measurement. The probable cause is a reused MSBuild node of another session.
2. Keep the shared compiler server on. Do not set `UseSharedCompilation=false`, and do not run `dotnet build-server shutdown`, because it also stops the servers of other sessions.
3. To isolate your builds from other sessions, set your own `SharedCompilationId`, for example `SharedCompilationId=umpire-<task>`.
4. Stop only your own processes, by PID.
