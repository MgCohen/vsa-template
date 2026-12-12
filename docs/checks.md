# Checks

This guide lists each check group of the repository: its purpose, the place of its code, its base class and one sample. A check group is a family of checks with one purpose. The gates that run the groups are in `docs/testing.md`. The rules themselves are in `docs/architecture-rules.md`.

## Groups that check the code in a build

The first three groups run in the compiler. The engine runs the others after the build of a root project. One model check, the trait check (`UMP020303`), also runs in the compiler as the type check of the compile.

| Group | Purpose | Codes | Runs in |
|---|---|---|---|
| Compiler | The code compiles | `CS` | Compile |
| .NET analyzers | Style and quality of this repository | `IDE`, `CA` | Compile |
| Code rules | The form of one file or type | `UMP01` | Compile |
| Definition rules | Which part can use which part | None: data | Engine |
| App rules | More rules for one app | None: data | Engine |
| Model checks | Apply the rule lines to the types | `UMP02`, `UMP0308xx` | Engine, and the compile for `UMP020303` |
| Operation findings | The setup of the check is correct | `UMP03`, not `UMP0308xx` | Engine and the build hook |

- A code rule has one of two scopes. A rule with the base `KernelRule` runs in each compile (`UMP0101xx`). A rule with the base `VsaRule` runs only in a project whose app selects the VSA pack (`UMP0102xx`).
- A definition rule is a line of data, for example "Domain uses Domain.Shared". A model check is the code that reads these lines.

## Groups that are tests

| Group | Purpose | Fastest set |
|---|---|---|
| Unit tests | Logic of the framework and the engine | Inner loop |
| Definition tests | A type binds to the correct part | Inner loop |
| App unit tests | A handler of an app works | Inner loop |
| Browser tests | The Notes app works in a browser | Inner loop |
| Build tests | The packages work in a consumer build | Full set |

## Code places

| Group | Defined in | Base | Sample |
|---|---|---|---|
| .NET analyzers | Root `.editorconfig` | None | `dotnet_diagnostic.IDE0005.severity` |
| Code rules | `src/engine/App/Features/CodeCheck/Slices/CheckCode/` | `KernelRule`, `LimitRule`, `VsaRule` | `LineLengthRule.cs`, `RecordPayloadRule.cs` |
| Definition rules | `src/packs/Vsa/Definition/VsaDefinition.cs` | `Definition<TKernel>`, `RuleBook` | The method `Rules` |
| App rules | `<app>/Definition/` | `VsaDefinition` | `tests/Fixtures/Built/Shop/Definition/ShopDefinition.cs` |
| Model checks | `src/engine/App/Features/Model/Domain/Rules/` | `ArchCheck` | `AreCheck.cs` |
| Unit tests | `tests/<Area>.Tests/` | None | `tests/Rules.Tests/RuleValueOwnerTests.cs` |
| Definition tests | `src/packs/Vsa/Tests/Unit/` | `ArchitectureTest<TDefinition>` | `tests/Architecture.Tests/ArchitectureTestBaseTests.cs` |
| App unit tests | `<app>/App/Tests/` | `VsaUnitTest` | `tests/Fixtures/Notes/App/Tests/CreateNotePublisherTests.cs` |
| Build tests | `tests/Rules.Tests/`, `Consumer.Tests/`, `tests/Cli/`, `Release.Tests/` | None: `LocalFeed`, `Workspace` | `tests/Rules.Tests/FormattingBuildTests.cs` |

The tests of the code rules are in `tests/Rules.Tests/AnalyzerTests.cs`, with the Roslyn analyzer test library. To add a check, see "Add a rule" in `docs/architecture-rules.md`.

## What each trigger starts

| Trigger | Starts | Writes |
|---|---|---|
| Compile of a project | Compiler, .NET analyzers, code rules, the type check, the facts writer | `State/Facts/` |
| Build of a root project | The same. In this repository, no engine: one `UMP030005` line for each root project | `State/Facts/` |
| `-p:UmpireRunEngine=true` | The same, then the engine after the build of each root project: model checks and operation findings | `State/Facts/`, `State/Definitions/` |
| `-p:UmpireCheck=false` | Compiler, .NET analyzers, code rules, the facts writer. No type check and no engine | `State/Facts/` |
| `umpire check` | A build of the app, then the engine | `State/Facts/`, `State/Definitions/` |
| A test command | The test groups of its set. A test run with `--no-build` starts no compiler. The build tests build in temporary folders | Nothing in the repository |

The rule engine runs on command in this repository, until the work flow is stable. The root `Directory.Build.props` sets `UmpireEngine=false`, except with `-p:UmpireRunEngine=true` or for `umpire check` (`UmpireCheckProject`). The type check of each compile stays on. The full set (`docs/testing.md`), `ci.yml` and `publish.yml` build with `-p:UmpireRunEngine=true`, so each pull request keeps its `State/` files current. An app outside this repository runs the engine after each build of its root project.

```bash
dotnet build Umpire.slnx -p:UmpireRunEngine=true
```

That build starts the engine 3 times: for `src/engine/Entries/Console/Engine.Console.csproj`, `src/tooling/Umpire.Cli.csproj` and `src/tooling/Templates/SampleApp.csproj`. The fixtures in `tests/Fixtures/` set `UmpireCheck=false`.

## Rules that are off

Six style rules are off in this repository until the style cleanup, because each one has more than 80 findings: `UMP010101`, `UMP010104`, `UMP010105` and `UMP010106` (`NoWarn` in the root `Directory.Build.props`), and `IDE1006` and `CA1812` (root `.editorconfig`). The root `.editorconfig` also holds the rules that are off by decision, each with its reason.
