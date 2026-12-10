# Testing

This guide gives each gate of the repository and the inner loop: what it proves, what it cannot find, and what to do with its result. It also tells you how to choose the kind of a new test. The moment of each gate is in `docs/workflow.md`. The check groups are in `docs/checks.md`.

## Gates

A gate is a run that can stop a push or a merge: if it fails, the change does not go on.

| Gate | Purpose | Time |
|---|---|---|
| Full set | The change broke no logic, and the packages work in a consumer build | 2 min, local |
| CI | The trunk commit passes from a clean Linux clone. The gate for the next merge and for `main` | 9 min, after the merge |
| Review | The change agrees with the task | 2 to 10 min |

### Inner loop

The inner loop is not a gate. It is the fast part of the full set, for an answer during the work.

| Part | Content |
|---|---|
| Runs | The compiler, the analyzers and each test class with no build category |
| Needs | The .NET SDK of `global.json`, a build of the solution, Chromium for one class. No network |
| Finds | A compile error, a rule finding, a wrong result of code. No test reads a document of `docs/` |
| Cannot find | A fault of a package, of an MSBuild file or of a consumer build. A fault that only Linux or .NET 8 shows |

```bash
dotnet build Umpire.slnx
dotnet test --solution Umpire.slnx --no-build --filter "TestCategory!=Package&TestCategory!=Build" --ignore-exit-code 8
```

With the filter, some test projects run no test. `--ignore-exit-code 8` accepts that result.

### Full set

| Part | Content |
|---|---|
| Runs | The inner loop and the build tests: each class with the category `Package` or `Build` |
| Needs | All that the inner loop needs, and the global packages folder that the restore of the repository fills. No network. No edit of a file at the repository root or below `src/` during the run |
| Finds | A package with a wrong file, a build target that fails, a finding that does not show in a consumer build |
| Cannot find | A fault that only Linux or .NET 8 shows, when the run is on Windows |

```bash
dotnet build Umpire.slnx
dotnet test --solution Umpire.slnx --no-build
```

The first build test packs all packages one time into a feed in the temporary folder. The name of the feed is a hash of the files at the repository root and below `src/`, so an edit of one of them during the run makes each test process pack again.

### CI

| Part | Content |
|---|---|
| Runs | `ci.yml` on each push to the trunk: the build, the State step and the full set, on Linux with a .NET 8 folder |
| Needs | A merge into the trunk. A pull request has no CI run, and nobody waits for the run of the trunk |
| Finds | All that the full set finds, a `State/` file that is not current, a fault of path case, a fault on .NET 8 |
| Cannot find | A fault that only Windows shows in a build test. A fault of design |

```bash
gh run list --workflow ci.yml --branch integration/stop-1 --limit 1
gh run view <run> --log-failed
```

`publish.yml` runs the same full set on each push to `main`, then it packs and publishes.

### Review

| Part | Content |
|---|---|
| Runs | One agent reads the diff against the task, and searches the tree. No build and no test |
| Needs | The pushed branch and the text of the task |
| Finds | A document that is false after the change, a test that expects the old behavior, a missing test, a fault of design |
| Cannot find | A fault that only a run shows |

## Results of a gate

A gate that did not pass found a fault of the change. A gate that failed to run did not do its work, so it says nothing about the change.

| Result | Meaning | Next step |
|---|---|---|
| Passed | No finding | Go on |
| Passed with warnings | No finding that stops | Go on |
| Not passed | A fault of the change | Correct the change, run the failed part, then the gate |
| Failed to run | A fault of the gate | Find the cause one time, as below |

Read the output before you run again.

| Signal | Not passed | Failed to run |
|---|---|---|
| The output names | A test, or a code and a line | A tool, a process or a setup |
| The count of failures | Few, with different causes | Many, with one cause |
| A second run of the failed part | Fails in the same way | Passes, or fails differently |
| The same run on the base commit | Passes | Fails in the same way |

| Cause of a failed run | Action | The gate counts as |
|---|---|---|
| The machine or the process | Correct it, run the gate again | Not run, until green |
| A flaky test | Open an issue, name it in the pull request | Passed, if the test passes alone |
| A fault of the base commit | Open an issue, name it in the pull request | Passed, for the other parts |

- Do not run a full gate a second time before you read the output.
- Do not correct a fault of the base commit in the same pull request.
- Do not change a gate to make it pass.
- After 3 correction rounds, stop and ask (`docs/workflow.md`).
- CI runs on the trunk after the merge. For a red run, run the failed job again one time with `gh run rerun <run> --failed`. If it stays red, its correction is the next task.
- Warnings and skipped tests do not stop a gate. No gate reads the warning count.

To examine one failure, run one project or one class:

```bash
dotnet test --project tests/Rules.Tests --no-build
dotnet test --project tests/Rules.Tests --no-build --filter "FullyQualifiedName~FormattingBuildTests"
```

## Choose the kind of a test

Use the first kind in this list that can show the behavior.

1. **In process.** The test calls the code directly: a query of the engine, a model rule, a host on a `LocalHost`, the analyzer entry through the Roslyn analyzer test library. Most tests are of this kind. Each one takes less than 0.1 s.
2. **A referenced fixture.** The test project has a `ProjectReference` to a small module in `tests/Fixtures/`, and the test reads its types or its built DLL. The fixture builds with the solution, so the test itself runs in process.
3. **A built fixture in the repository.** The test runs the engine or the compiler on a fixture folder in `tests/Fixtures/` that the solution builds. Mark the class `[Category("Package")]`.
4. **An MSBuild evaluation or a target run with no compile.** The test writes a project in a temporary folder that imports the build files of `src/packages/Umpire/build/`. Then it reads a property or an item (`dotnet msbuild -getProperty`, `-getItem`), or it runs one target (`dotnet msbuild -restore -t:<target>`). It uses no local feed and takes 1 to 3 s. Use it for a behavior of a build file that shows with no compile: a condition of a target, the items of a project, an error of the check hook (`NestedProjectTests`, `CheckTargetTests`). Mark the class `[Category("Build")]`.
5. **A workspace.** The test copies a fixture to a temporary folder with `Workspace.Create(folder)` and builds it from the packages of the local feed. Use it only for a behavior that only a real consumer build shows: the build files of a package, the check after the build, the severity of a finding in the build output. Mark the class `[Category("Package")]`.
6. **A package test.** The test reads the packed files of the local feed (`LocalFeed.Path`) with no build. Mark the class `[Category("Package")]`.

A new workspace or a new pack needs a reason. Prefer one workspace for a class: build it one time in `[OneTimeSetUp]`, and give each test a fresh copy of the built folder (`BuiltCopy` in `tests/Rules.Tests/`). Do not make a workspace for each test case.

Each promise of Umpire that a build test proves has one real build for its main case, and at most one more for its main opposite case. The builds for the other switch, config and app variants were removed on purpose on 2026-12-10: issue [#724](https://github.com/MgCohen/vsa-template/issues/724) lists each removed variant and the promise that has no test now.

## The categories

| Category | Put it on | The inner loop |
|---|---|---|
| `Package` | Each class that packs the framework (`LocalFeed`) or builds a `Workspace` | Skips it |
| `Build` | Each class that runs MSBuild or `dotnet build` with no local feed: `BundleSourceTests`, `CheckTargetTests`, `CommitBuildTests`, `NestedProjectTests` and `SharedCompilerTests` | Skips it |
| `Browser` | Each class that drives a real browser (`tests/Browser.Tests/`) | Runs it: the smoke test takes about 3 s |

Put the category on the class, not on a single test. A class with no category is a class of the inner loop, so each of its tests must be fast.

## Run slow classes at the same time

NUnit runs the classes of one test project one after the other, unless a class says otherwise. The test projects run at the same time. So the slowest project sets the time of the full set.

- A class with its own workspace and no shared state can run at the same time as other such classes: `[Parallelizable(ParallelScope.Self)]` (for example `DefinitionBuildTests` and `SeverityBuildTests`, which share the base `ShopBuildTests` but each have their own workspace).
- A class whose test cases share no state can run its cases at the same time: `[Parallelizable(ParallelScope.Children)]`.
- A class that changes a global state (the compiler server, an environment variable, a file of the repository) stays `[NonParallelizable]` (for example `SharedCompilerTests`).
- Two tests that change or read the same fixture folder take `FixtureLock.Take(fixture)`. The lock works across test processes and across the threads of one process.
- If a class reads the `State/` files of a fixture or of `src/` with no lock, it stays in series and gets no attribute (for example `StateSourcesTests` and `SourceLibraryTests`). A class with a time limit for a wait also stays in series (for example `StateFileTests`).

## FixtureLock

`FixtureLock.Take(fixture)` is a lock file in `artifacts/fixture-locks/`. Take it:

- in a test that changes a file of a fixture in `tests/Fixtures/`, and
- in a test that reads the files of a fixture while another test process can change them (for example the parity test and the copy of Notes).

Hold the lock only for the time that the test uses the files.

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

- Engine.Tests set the CI time in these runs: its 66 classes ran one after the other.
- 93 tests use 89% of the test time. Each one builds, packs or runs the engine.
- The about 2,150 in-process tests take about 60 s in total.

To make the full set faster, remove builds.
