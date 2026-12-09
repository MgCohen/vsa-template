# Testing

This guide tells you how to choose the kind of a new test, how to keep the test sets fast, and how to find a slow test. The commands, the test projects and the `tests/Shared` helpers are in `AGENTS.md`, section "Tests".

## The test sets

| Set | When | Commands | Budget on 4 cores |
|---|---|---|---|
| None | During the edits of a plan step | | |
| Inner loop | Optional, for a change in many projects | `dotnet build Umpire.slnx`, then `dotnet test --solution Umpire.slnx --no-build --filter "TestCategory!=Package&TestCategory!=Build" --ignore-exit-code 8` | 1 min for the tests |
| Full set | Local checks, before the draft PR, and one time on the top PR of a stack, after the rebase onto main (`docs/workflow.md`) | `dotnet build Umpire.slnx`, then `dotnet test --solution Umpire.slnx --no-build` | 5 min for the tests, plus about 1 min if the feed is new |
| Done set | Before the done report of a worker | `pwsh scripts/done-gate.ps1` (see "The done gate"). CI runs the tests | 5 min, plus about 3 min if the main cache is new |

## CI

| Workflow | Runs on | Test step |
|---|---|---|
| `ci.yml` | Each pull request, also a PR of a stack, and by hand. A new push stops the run of the old commit. A docs PR runs the tests too, because `CodeTests` reads each `*.md` file | The full set on Linux, with a .NET 8 folder in `UMPIRE_NET8_DOTNET_ROOT` |
| `publish.yml` | Each push to `main` and each tag `v*` | The same full set, then the pack and the push |

- The done report of a PR waits for green CI: `gh pr checks <pr> --watch`.
- CI runs on Linux only. A PR that changes path or process code also runs the full set locally on Windows.

One run varies (a new feed pack, the CPU load, a cold compiler). So only a PR that claims a change in test time runs the full set more than one time and gives the median.

## The done gate

`scripts/done-gate.ps1` runs the done set. It writes one result line for each part, and its exit code is 1 if a part fails.

| Part | Check |
|---|---|
| a build | `dotnet run solution.cs`, then `dotnet build Umpire.slnx --no-incremental` |
| c warnings | The warning count of each file is not higher than on main |
| d state | After a second build, `git status` shows no change in a `State/` folder |

Part c compares with a cache of the main warnings:

- The cache file is `artifacts/done-gate/main-<sha>.warnings.json`. `<sha>` is the merge base of `HEAD` and `origin/main`. Git ignores the folder.
- If no cache file exists for that SHA, the script builds main in a temporary worktree (`artifacts/done-gate/.main-wt`), writes the cache file and removes the worktree. It also deletes the cache files of other SHAs.
- To build main again, run `pwsh scripts/done-gate.ps1 -RefreshMain`.
- The build logs are in `artifacts/done-gate/`.

## A test that fails

1. Run the failed test alone one time, with `--filter "FullyQualifiedName~<Test>"`.
2. If it fails again, it is a real failure. Fix it.
3. If it passes, the test is flaky: it fails and passes on the same code. Open a GitHub issue for it, or add a comment to its open issue. Then continue.

The budget is a guideline, not a failing check. If a PR makes a set go over its budget, the PR text says why. If a workaround makes the build or the tests slower (for example a compiler server that is off), open an issue with its cost.

## Choose the kind of a test

Use the first kind in this list that can show the behavior.

1. **In process.** The test calls the code directly: a query of the engine, a model rule, a host on a `LocalHost`, the analyzer entry through the Roslyn analyzer test library. Most tests are of this kind. Each one takes less than 0.1 s.
2. **A referenced fixture.** The test project has a `ProjectReference` to a small module in `tests/Fixtures/`, and the test reads its types or its built DLL. The fixture builds with the solution, so the test itself runs in process.
3. **A built fixture in the repository.** The test runs the engine or the compiler on a fixture folder in `tests/Fixtures/` that the solution builds. Mark the class `[Category("Package")]`.
4. **A workspace.** The test copies a fixture to a temporary folder with `Workspace.Create(folder)` and builds it from the packages of the local feed. Use it only for a behavior that only a real consumer build shows: the build files of a package, the check after the build, the severity of a finding in the build output. Mark the class `[Category("Package")]`.
5. **A package test.** The test reads the packed files of the local feed (`LocalFeed.Path`) with no build. Mark the class `[Category("Package")]`.

A new workspace or a new pack needs a reason. Prefer one workspace for a class: build it one time in `[OneTimeSetUp]`, and give each test a fresh copy of the built folder (`BuiltCopy` in `tests/Rules.Tests/`). Do not make a workspace for each test case.

## The categories

| Category | Put it on | The inner loop |
|---|---|---|
| `Package` | Each class that packs the framework (`LocalFeed`) or builds a `Workspace` | Skips it |
| `Build` | Each class that runs MSBuild or `dotnet build` with no local feed: `BundleSourceTests`, `CommitStampTests` and `SharedCompilerTests` | Skips it |
| `Browser` | Each class that drives a real browser (`tests/Browser.Tests/`) | Runs it: the smoke test takes about 3 s |

Put the category on the class, not on a single test. A class with no category is a class of the inner loop, so each of its tests must be fast.

## Run slow classes at the same time

NUnit runs the classes of one test project one after the other, unless a class says otherwise. The test projects run at the same time. So the slowest project sets the time of the full set.

- A class with its own workspace and no shared state can run at the same time as other such classes: `[Parallelizable(ParallelScope.Self)]` (for example `DefinitionBuildTests` and `SeverityBuildTests`, which share the base `ShopBuildTests` but each have their own workspace).
- A class whose test cases share no state can run its cases at the same time: `[Parallelizable(ParallelScope.Children)]`.
- A class that changes a global state (the compiler server, an environment variable, a file of the repository) stays `[NonParallelizable]` (for example `SharedCompilerTests`).
- Two tests that change or read the same fixture folder take `FixtureLock.Take(fixture)`. The lock works across test processes and across the threads of one process.

## FixtureLock

`FixtureLock.Take(fixture)` is a lock file in `artifacts/fixture-locks/`. Take it:

- in a test that changes a file of a fixture in `tests/Fixtures/`, and
- in a test that reads the files of a fixture while another test process can change them (for example the parity test and the copy of Notes).

Hold the lock only for the time that the test uses the files.

## KeptStamps

A test that runs the engine in process on a block of the repository writes the `State/Stamps/` files of that block. `KeptStamps.Under(folder)` saves each `State/Stamps/` folder under `folder` and writes it back on `Dispose`. The root `[SetUpFixture]` of Engine.Tests (`KeptStampsFixture`) keeps all stamps of the repository for the whole run. If a new test project runs the engine on a block of the repository, give it the same fixture.

## Browser tests

`tests/Browser.Tests/` drives a real Chromium with Playwright (`Microsoft.Playwright`) on `tests/Fixtures/Notes`. The test project builds Notes first, and the tests run its output folder as a real web server.

| Helper | Use |
|---|---|
| `NotesServer.StartAsync()` | Starts `Notes.dll` on a free port of `127.0.0.1` (`ASPNETCORE_ENVIRONMENT=Development`), waits for an HTTP 200 on `/`, and gives `Url`. `DisposeAsync()` stops the process tree by its PID |
| `NotesBrowser.StartAsync(server)` | Starts one headless Chromium for the server |
| `browser.OpenPageAsync()` | Opens `/` in a new browser context (one tab with its own Blazor circuit) and waits until the circuit renders. Call it two times for two tabs |
| `NotesPage` | The selectors of the page: `TitleInput` (label `Title`), `AddButton` (button `Add`), `Notes` (each list item), `Note(title)`, and `CreateNoteAsync(title)` |

A test class takes `FixtureLock.Take("Notes")`, because other tests change the files of Notes.

Each version of Playwright uses one browser revision: `Microsoft.Playwright` 1.65.1 uses Chromium revision 1255. If that revision is not in `%LOCALAPPDATA%\ms-playwright\` (Linux: `~/.cache/ms-playwright/`), the test fails with "Executable doesn't exist". To install the browser on a new machine, build the test project, then run:

```powershell
pwsh artifacts/bin/Browser.Tests/debug/playwright.ps1 install chromium
```

After a change of the Playwright version in `Directory.Packages.props`, install the browser again.

Run only the browser tests:

```bash
dotnet test --project tests/Browser.Tests --no-build
```

## Find a slow test

1. Run a set with a TRX report:

   ```bash
   dotnet test --solution Umpire.slnx --no-build --report-trx --results-directory artifacts/test-results
   ```

   Each NUnit test project of this repository has the TRX extension (`Microsoft.Testing.Extensions.TrxReport`, in the root `Directory.Build.targets`). A consumer test project does not get it.
2. List the slowest test projects, classes and tests:

   ```bash
   dotnet run scripts/testtimes/testtimes.cs -- artifacts/test-results 20
   ```

   The first table gives the wall time of each test project. The longest project sets the time of the full set. The other two tables give the sum of the test times of each class and the time of each test.
3. Look first at the classes that build. A build takes 1 to 40 s, and a code test takes less than 0.1 s. To make a set faster, change the build tests, not the code tests.

## Times at stop-1

The full set has 2,225 tests (4 skipped on CI). CI runs it on Linux with 4 vCPU and takes 7 to 9 min. The local times come from a full run on 2026-12-06 on a 4-core machine (2,247 tests).

| Project | Tests | Local wall (s) | CI run 1 | CI run 2 |
|---|---|---|---|---|
| Engine.Tests | 670 | 115 | 6 min 53 s | 8 min 40 s |
| Cli.Tests | 174 | 101 | 4 min 20 s | 5 min 10 s |
| Consumer.Tests | 47 | 45 | 3 min 31 s | 5 min 04 s |
| Rules.Tests | 222 | 114 | 3 min 12 s | 3 min 40 s |
| Release.Tests | 22 | 15 | 1 min 46 s | 2 min 00 s |
| Architecture.Tests | 483 | 21 | 57 s | 1 min 23 s |
| Composition.Tests | 287 | 5 | 5 s | 7 s |
| Framework.Tests | 321 | 5 | 4 s | 6 s |
| Notes.Tests, Ecs.Tests, App.Tests, Browser.Tests | 21 | 13 | 10 s | 15 s |
| Full set | 2,247 | | 7 min 00 s | 8 min 41 s |

- Engine.Tests sets the CI time: its 66 classes run one after the other.
- 93 tests use 89% of the test time. Each one builds, packs or runs the engine.
- The about 2,150 in-process tests take about 60 s in total.

To make the full set faster, remove builds.
