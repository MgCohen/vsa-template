# VSA checks

The VSA checks ship with the framework and run on the modules of the consumer. Libraries do the work: the .NET analyzers, Roslyn, `System.Reflection.Metadata`, NUnit and NSubstitute. VSA adds base classes and one architecture definition (`src/packs/Vsa/Definition/VsaDefinition.cs`, see `architecture-engine.md`).

## Levels

| Group | Level | Package | IDs |
|---|---|---|---|
| Editor and build | Analyzers | Built-in .NET analyzers + the analyzer entry of the engine (package `Umpire.Engine`) | `CAxxxx`, `IDExxxx`, `UMP01xxxx` |
| Build of the host | Architecture | The rule engine in the package `Umpire.Engine` (the check model) | `UMP02xxxx` |
| Tests | Unit | `Umpire.Vsa.Testing.Unit` (NUnit, NSubstitute) | None |
| Tests | End-to-end | `Umpire.Vsa.Testing.EndToEnd` | Not started |

The editor and the build run the first group in each consumer project. The build of the host project runs the architecture checks. The last group runs in a consumer test project.

## Rules

| ID | Level | Rule |
|---|---|---|
| `UMP010201` | Analyzers | Requests and responses are records. A record that is not sealed passes, so a request can derive from another request. An abstract request base is not checked. Option: `check_responses`. A team that wants sealed payloads states it in its definition with the `Sealed` and `Record` traits. |
| `UMP010001` | Analyzers | Each option of each running rule has a valid value: from the config, or the default of its rule. |
| `UMP010002` | Analyzers | The `.umpireconfig` file of the block is valid TOML. Else the Umpire rules do not run. |
| `UMP010003` | Analyzers | The analyzer entry loads the engine and each DLL that it needs. Else the Umpire rules do not run. |
| `UMP010004` | Analyzers | Info: the Umpire rules that `NoWarn`, `.editorconfig` or the `.umpireconfig` file turn off in the project. A `#pragma warning disable` in one file gives no line. |
| `UMP010005` | Analyzers | Each `umpire.*` table of `.umpireconfig` is a section (`umpire.messages`, `umpire.paths`, `umpire.check`) or a rule code (`umpire.UMP010101`). |
| `UMP010101` | Analyzers | A line has at most `max` characters. Formatting, warning. |
| `UMP010102` | Analyzers | A method, constructor, accessor or local function has at most `max` lines. Formatting, warning. |
| `UMP010103` | Analyzers | A file has at most `max` lines. Formatting, warning. |
| `UMP010104` | Analyzers | A file has one top-level type. Option `allow_same_name` permits `Module` and `Module<T>`. Formatting, warning. |
| `UMP010105` | Analyzers | Members are ordered by kind, then by access, then static before instance. Options: `kind_order`, `access_order`, `static_first`. Formatting, warning. |
| `UMP010106` | Analyzers | The code has no comments: no `//`, no `/* */`, no `///` and no `/** */`, also after a directive such as `#pragma`. A directive, for example `#region`, is not a comment. Code in an inactive `#if` is not checked. Formatting, warning. |
| `UMP010107` | Analyzers | A `Configure`, `Define` or `Rules` override of a definition (a `Definition`, a `Block` record or a concept) does not call its base level. The engine calls each level of the inheritance chain, from the base down. Warning. |
| `UMP020205` | Architecture | A warning: a reference folder (`umpire.check.references`) does not exist, so the checks do not read its DLLs. |
| `UMP020206` | Architecture | A warning: a value in `umpire.check.folder_aliases` is not a list of folders, so the checks do not use it. |
| `UMP020303` | Architecture | Each type of a part has the traits that `Are` needs. See "Content of a part" in `architecture-engine.md`. |
| `UMP03xxxx` | Engine | The engine run: a step throws or is skipped, the check entries, the projects of a block, a version, the load of the app. One table: "Engine codes" in `architecture-engine.md`. |

Each ID is `UMP` and six digits: the area (2), the group (2) and the case (2). Area `01` is the code check of the engine: group `00` the base (`UMP010001` to `UMP010005`), `01` the kernel rules (`KernelRule`), `02` the VSA rules (`VsaRule`). Area `02` is the rule findings of the engine: `02` the settings of the check, `03` the traits. Area `03` is the engine run: group `00` the run, then one group for each step. `tests/Rules.Tests/CodeTests.cs` and `tests/Engine.Tests/CodeTests.cs` check the form.

Retired analyzer IDs: `UMP010202`, `UMP010203`, `UMP010204`, `UMP010205`, `UMP010206` and `UMP010207`. Do not use a retired ID again (`CodeTests`).

### Rule lines of the VSA definition

`VsaDefinition.Rules` has these lines. Each code is in the table above. No check examines a use rule (`Uses`, `Denies`). `VsaAppTests` has a type that obeys and a type that breaks each line.

| Rule | Line | Code |
|---|---|---|
| A request and a response of a feature is a record (a class or a struct) or an abstract class | `For<Requests.Contracts>().Under<Feature>().Are(Trait.Record \| Trait.Abstract)` | `UMP020303` |
| An event handler uses no request and no response | `For<Events.Handlers>().Denies<Requests.Contracts>()` | Not checked |
| A `Domain.Shared` type is immutable | `For<Domain.Shared>().Are<Immutable>()` | `UMP020303` |
| A presenter implements `IIntegrationEventHandler<TEvent>` of the kernel | `For<Presenters>().Uses<Requests>().And<Events>().Under<Kernel>()` | Not checked |

A presenter also does not use `Pipelines`: no rule lets `Presenters` use `KernelParts.Messages` (the bus of the kernel). `IBus` is in `MessagesParts.Contracts`, so each layer that publishes uses it. The old rule "a presenter does not publish events" was a rule on the type of the publisher. With one bus, it comes back later as a rule on the creation of event types. The marker `IHandler<T>` is in `MessagesParts.Contracts`, so a presenter can implement an event handler interface.

`UMP010201` also runs, because the record line does not read these cases:

- A request or a response of a plugin module, or of a module kind of a pack variant that does not derive from `Feature`.
- A request or a response in `Slices/Shared/`.
- A nested request or a nested response.

The option `check_responses` is only for `UMP010201`. The record line always checks a response of a feature, and it does not permit an interface that derives from `IRequest<TResponse>` or `IResponse`.

The deny lines check the part of the used type:

- A request type in `Slices/Shared/` is in the part `Slice.Shared`. The deny lines do not read it.
- The last rule wins. Add `.Under<Feature>()` to an app line, or write the deny line again after it.

### Rules between the kernel layers

`VsaDefinition.KernelRules` gives the uses between the VSA kernel layers. The kernel is one project (`Umpire.Vsa.csproj`), so no project reference enforces them. A kernel part uses its own part and:

| Kernel part | Kernel parts that it uses |
|---|---|
| `Domain`, `Requests`, `Events`, `Commands` | None |
| `Infrastructure` | `Domain` |
| `Presenters` | `Requests`, `Events` |
| `Views` | `Presenters` and the parts that `Presenters` uses |
| The top of the kernel (`VsaKernel`) | Each kernel part |

The rules do not limit the uses of `Core`, the uses to and from the top of the kernel, or a new top layer of a pack variant. A part below a VSA layer, or a record that derives from a VSA layer, has the rules of that layer.

The check of `src/packs/Vsa/` uses `PackDefinition`, which permits each use between kernel parts and does not read these rules. So the kernel layer rules have no check until the engine use rule comes back (`RuleCodes.All`).

## Disabled rules

If the design of an analyzer or a rule is not clear, it is disabled, not deleted. Each disabled rule has a row in issue #143, and the review of all rows comes before 0.1.0. Its class sets `IsOnByDefault => false`, so the code check does not run it. The code and the tests of each disabled rule stay. If the user decides to remove a disabled rule, its ID becomes a retired ID. A consumer can turn a rule on in the `.umpireconfig` file of its block, for example `umpire.<code>.severity = "warning"`.

No rule is disabled now, so the table has no row.

| Code | Class | Why disabled | Issue |
|---|---|---|---|

To disable a rule, set `IsOnByDefault => false` on its class and add a row here and in #143.

## Plugin modules

A plugin module has the layers of a module and the folder layout of the framework: one folder for each layer, and no slices (see `slice-layout.md`). It is for the base types of the app, as the VSA pack (`src/packs/Vsa`) is the base of each layer. The VSA definition gives its rules:

| Rule | Check |
|---|---|
| A plugin module uses no feature module | Not checked |
| The `Domain` of a plugin module uses no `Domain` of another plugin module | Not checked |
| A module class uses the plugin modules | Not checked |
| `Infrastructure` uses the message kind parts `Requests`, `Events` and `Commands` (the pipeline step bases of the kernel and of a plugin module), not their role parts | Not checked |
| A module has exactly one module class (`For<Module>(Depth.Self).HasTypes<Umpire.Kernels.Module>().Exactly(1)`) | The host at startup, for two module classes |
| A plugin layer uses the same layer of another plugin module (the plugin group is open) | Permitted |

## The host part

The app part `Host` is the folder `App/Host/` of the app, for custom host code only. The kernel part `Hosts` is the folder `src/framework/Kernel/Hosts/` of the root `Core`: `Umpire.Hosts.Web` and `Umpire.Hosts.Console`. The app class and `Program.cs` are at the top of `App/`, so they bind to the `App` root.

| Rule | Check |
|---|---|
| `Host` uses the top of the kernel (`Kernel`, `Depth.Self`: `VsaKernel`), the core (`Core`, with `Hosts`) and `UmpireLibraries` | Not checked |
| `Host` uses the module class of a module (`For<Host>().Uses<Module>(Depth.Self)`), for example a module list in `FixedModules`, and no other part of a module | Not checked |
| The top of a module folder holds only the module class: exactly one `Umpire.Kernels.Module` class, and at most one type (`For<Module>(Depth.Self).HasTypes<object>().AtMost(1)`). Move a helper into a layer folder | Not checked |
| The `App` root (`Depth.Self`) uses `Host`, `Definition`, the top of the kernel (`Depth.Self`), `Core`, `UmpireLibraries` and `Pack` | Not checked |
| `Views` uses the `Hosts` part of the kernel (`ViewsRoot` is in `Umpire.Hosts.Web`) | Not checked |

The project references do not enforce the layers. The Umpire packages give each project the base of each layer, and the rule engine checks the trait rules after the build (see `architecture-engine.md`).

The host finds the module classes from the types, with no build records:

| Fact | Source |
|---|---|
| Module class | A public, top-level class that inherits `Module` |
| Module name | The last part of the namespace of the module class |
| Plugin module | The module folder is in `Plugins/` |

One assembly can have many modules. Two module classes in one module namespace stop startup. A nested or internal class that inherits `Module`, for example in a test, does not make a module class.

The host configures all modules in one ordinal order of name: a plugin module has no place of its own. The host gets the plugin modules through the module classes, so an app with no module does not load its plugin modules.

## Code check: the analyzer entry and `CodeRule`

All Umpire analyzer rules are rules of the code check operation of the engine. The only Umpire analyzer DLL is the analyzer entry of the engine (`src/engine/Entries/Analyzer/`, assembly `Umpire.Engine.Analyzer`). It reads the facts of the compilation, and the engine checks them.

```
compiler (Roslyn 4.10 or later)
 └─ EngineAnalyzer: compilation start, each file, each named type, compilation end
     └─ CompileApp: EngineApp on a CompileHost, composed one time for each compiler process (static Lazy)
         └─ host.SendAsync(CompileJobRequest): the compile job
             ├─ CheckCode: the code rules (CodeRule) on the facts of one file or one type
             └─ CheckCompilation: the type checks of the check model (only with a state folder)
```

| Stage | The entry sends | The engine gives |
|---|---|---|
| `Start` | The project facts: the `.umpireconfig` text, the rules that the compiler turns off, the build properties | `UMP010001`, `UMP010002`, `UMP030801` (reported at the end) |
| `File` | The facts of one source file: the lines, the comments, the types, the members, the methods, the base calls | The format findings (`UMP0101xx`) |
| `Type` | The facts of one named type: its name, its kind, its request and response | `UMP010201` and the type findings of the check model (`UMP02xxxx`) |
| `End` | Compile errors (only for a project of the check model) | The data findings of the check model (`UMP0308xx`) |

The entry gives two facts through fact sources (`CompileHost`): the pack selection (`PackSource`, `PackSelection`) and the facts of the check model (`ModelSource`, `CompileFacts`). The engine asks for them only when a rule needs them. The entry composes the app with a fixed module list (`FixedModules`) and with no module settings, because the compiler folder is not the folder of an app. It does no file I/O of its own: the engine reads the state of the check model.

A rule is one class on a group base in `src/engine/App/Features/CodeCheck/Slices/CheckCode/`: `KernelRule` (group `01`, about any code) or `VsaRule` (group `02`, only in a compilation that selects the VSA pack). The engine finds each rule class in its assembly (`CodeRule.All`). A rule sets its `Number`, its `Title`, its `Message` and the defaults of its options, and it checks the facts of a file or of a type. A rule option wins over a global option.

```csharp
public sealed class RecordPayloadRule : VsaRule {
    public const string CheckResponsesKey = "check_responses";

    public override int Number => 1;

    public override IReadOnlyList<RuleOption> Options { get; } = [RuleOption.Bool(CheckResponsesKey, true)];

    public override string Title => "Requests and responses are records";

    public override string Message => "{0} is {1}. Make it a record.";

    public override IEnumerable<CodeFinding> Check(CodeType type, RuleOptions options) { ... }
}
```

```toml
umpire.UMP010201.severity = "error"       # error, warning, suggestion, or none (the rule does not run)
umpire.check_responses = false            # global option
umpire.UMP010201.check_responses = true   # rule option
```

Each analyzer finding is a warning by default. The check mode does not change it. `TreatWarningsAsErrors` does not make it an error (see `Umpire.Codes.props` in `architecture-engine.md`).

A `dotnet_diagnostic.UMP010201.severity` key in an `.editorconfig` of the consumer also works: the compiler applies it over the Umpire severity. With `TreatWarningsAsErrors`, the value `error` has no effect there: use `WarningsAsErrors` or `umpire.<ID>.severity`. It cannot start a rule that is off on its class (`IsOnByDefault => false`): only `umpire.<ID>.severity` starts that rule.

## Rule files

| File | Holds |
|---|---|
| `.editorconfig` (repository root) | The style of this repository: the built-in .NET rules, editor and code style options, severities. A test section turns off CA1707 (underscores in test names). No `UMP` key |
| `.umpireconfig` (block root) | The rule values and severities of the block (`umpire.<ID>.<key>`). The defaults are on the rule classes |
| `Directory.Build.props` (repository root) | The style switches of this repository: `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, the formatting rules as warnings, and the Umpire codes that are errors (`WarningsAsErrors`) |

`Umpire.After.targets` of the package `Umpire` gives `.umpireconfig` to the compiler as an additional file. The analyzer entry gives its text to the compile job, and the engine reads it with Umpire.Config (`CodeConfig`). If the file is not valid TOML, the build gives `UMP010002`, and the Umpire rules do not run. The definition holds no analyzer value.

### The analyzer entry in the compiler

The compiler owns some assemblies, for example Roslyn and `System.Collections.Immutable` (SCI). An analyzer always gets the copy of the compiler. The oldest supported compiler is the one of Unity 6: Roslyn 4.10 with SCI 8.0. The compiler loads a dependency of an analyzer only if that file is an analyzer item, so each DLL of the entry is an analyzer item from one folder.

| Analyzer item | Source |
|---|---|
| `Umpire.Engine.Analyzer.dll` | The entry |
| `Umpire.Engine.dll`, `Umpire.Engine.Versions.dll` | The engine core |
| `Umpire.dll`, `Umpire.Vsa.dll`, `Umpire.Definition.dll`, `Umpire.Vsa.Definition.dll` | The bundles |
| `Microsoft.Extensions.*`, `Microsoft.Bcl.AsyncInterfaces.dll` | The dependency injection |
| `System.Reflection.MetadataLoadContext.dll` and others | The other dependencies of the engine core |

- The compiler gives `Microsoft.CodeAnalysis*` and the `System.*` libraries, so they are not analyzer items. `System.Reflection.MetadataLoadContext` is not in the runtime, so it is an analyzer item.
- The package `Umpire.Engine` holds the items in `analyzers/dotnet/cs/`. The package `Umpire` depends on it, so each project with an Umpire package gets the analyzer.
- In this repository, `src/packages/SourceMode/Umpire.EngineAnalyzer.targets` makes each DLL of the output folder of the entry an analyzer item.
- The engine core of the analyzer targets `netstandard2.0` and uses SCI and `System.Reflection.Metadata` 8.0 (`System.Reflection.MetadataLoadContext` 8.0.1).
- `AnalyzerRoslynTests` checks that each Umpire analyzer DLL references only the assemblies of the Unity compiler, at the Unity version or lower, the `System` libraries of .NET 8, and the other analyzer items.
- `AnalyzerLoadTests` compiles a file with a real .NET 8 compiler (Roslyn 4.10, SCI 8.0), for example the one of a Unity 6 install, with the analyzer items and a `.umpireconfig`. If the computer has no .NET 8 compiler, the test is ignored. `UMPIRE_NET8_DOTNET_ROOT` selects a dotnet folder.
- `SharedCompilerTests` checks that a deleted copy of an analyzer DLL on the compiler server does not stop the rules (`CS8032`).

The Umpire packages ship no native style: no .NET rule severity, no `TreatWarningsAsErrors` and no `AnalysisLevel`. A consumer app sets its own style in its `.editorconfig`. The root `.editorconfig` and `Directory.Build.props` are the style of this repository only. `src/packages/SourceMode/Umpire.SourceMode.props` also sets `AnalysisLevel = latest-recommended` for the apps of this repository (the engine, the fixtures and the templates). `src/packages/SourceMode/Umpire.EngineAnalyzer.targets` has the one reference to the analyzer entry: `Directory.Build.targets` imports it for the framework projects, and `Umpire.SourceMode.targets` for each source mode project (`docs/build.md`). Each code rule runs on the framework code too, also the module rules (a VSA rule runs where its pack is selected).

The analyzer of this repository is the analyzer build of the entry (`UmpireAnalyzerBuild=true`, in the root `Directory.Build.props`). The entry and the engine core build on the bundles, in the output folder `<config>-analyzer`, with no analyzer and no check. The restore does not see the reference to the entry (`MSBuildIsRestoring`). The bundles get no analyzer (`UmpireNoAnalyzer`), because the analyzer builds on them, and the runtime projects check the same files. Thus each runtime project, the engine and the entry get the analyzer, and no project is a dependency of its own analyzer.

The base makes the ID (`UMP01` + group + number). The entry makes the descriptors from the codes that the compile job gives at the stage `Load` (`CodeRule.All`, `CodeRule.Notices` and the codes of the check model), with the message format `{0}`. The entry owns `UMP010003`, because it reports this code when the engine does not load. Tests find a rule by its type, for example `new LineLengthRule().Id`.

A rule lists its options in `Options`, each with its default on the class. The lookup is: `umpire.<rule ID>.<key>`, then `umpire.<key>`, then the default. At the start of a compilation, the code check checks each option. If a value is not valid, or an option has no default and no value, it reports `UMP010001`, and that rule does not run. A consumer changes a value in the `.umpireconfig` file of its block.

## Formatting rules

In this repository, the formatting rules are warnings, so a build does not fail on them (`WarningsNotAsErrors` in the root `Directory.Build.props`). Six rules are off in this repository until the style cleanup: `IDE1006` and `CA1812` (root `.editorconfig`), and `UMP010101`, `UMP010104`, `UMP010105` and `UMP010106` (`NoWarn` in the root `Directory.Build.props`).

| Rule | Checks | Option |
|---|---|---|
| `IDE0055` | Relaxed until 0.1.0: each brace on the line of its statement, and `else`, `catch` and `finally` on the line of the closing brace. Target value: each brace on its own line (Allman), and `else`, `catch` and `finally` on a new line | `csharp_new_line_before_open_brace`, `csharp_new_line_before_else`, `csharp_new_line_before_catch`, `csharp_new_line_before_finally` |
| `IDE0011` | Braces on each `if`, `for`, `while` | `csharp_prefer_braces` |
| `IDE2000` | No two blank lines in a row | `dotnet_style_allow_multiple_blank_lines_experimental` |
| `IDE0008` | Relaxed until 0.1.0: `var` is correct everywhere. Target value: explicit type, except where the line shows the type | `csharp_style_var_*` |
| `IDE0040` | Relaxed until 0.1.0: off. Target value: access modifier on each member, except in an interface | `dotnet_style_require_accessibility_modifiers` |
| `IDE0055` | One statement on each line | `csharp_preserve_single_line_statements` |
| `IDE2002` | No blank line between two closing braces | `csharp_style_allow_blank_lines_between_consecutive_braces_experimental` |
| `IDE0036` | Modifiers in the default order | `csharp_preferred_modifier_order` |
| `IDE0049` | `int`, not `Int32` (editor only) | `dotnet_style_predefined_type_*` |
| `IDE0054` | `x += 1`, not `x = x + 1` | `dotnet_style_prefer_compound_assignment` |
| `IDE1005` | `Changed?.Invoke(...)` | `csharp_style_conditional_delegate_call` |
| `IDE0083` | `is not`, not `!(x is T)` | `csharp_style_prefer_not_pattern` |
| `IDE0021`, `IDE0022`, `IDE0061` | Block body for constructors, methods and local functions. `IDE0022` is relaxed until 0.1.0: off. Target value: a block body for methods | `csharp_style_expression_bodied_*` |
| `IDE0023`–`IDE0027`, `IDE0053` | `=>` for operators, properties, indexers, accessors and lambdas when it fits on one line (`IDE0053` editor only) | `csharp_style_expression_bodied_*` |
| `IDE1006` | Names: `I` + PascalCase interfaces, `T` + PascalCase type parameters, PascalCase types, members and constants, camelCase private fields, parameters and locals | `dotnet_naming_*` |
| `IDE0051`, `IDE0052` | No private member that no code uses, or that code writes and never reads | |
| `IDE0059` | No value that no code reads. Fix: `_ = Save(order);` | `csharp_style_unused_value_assignment_preference` |
| `IDE0060` | No parameter that no code uses | `dotnet_code_quality_unused_parameters` |
| `IDE0005` | No `using` that the file does not need | `GenerateDocumentationFile` in the root `Directory.Build.props` |
| `IDE0004` | No cast to the type that the value already has | |
| `IDE0079` | No suppression that hides no warning (editor only) | |
| `CA1052`, `CA1012` | A class with only static members is `static`. An abstract class has no public constructor | `dotnet_code_quality.<ID>.api_surface` |
| `CA2000` | Dispose each `IDisposable` object | |
| `CA1849` | No blocking call, such as `.Result`, in an `async` method | |
| `CA1812` | An internal or private class that no code creates | Handlers and the types that dependency injection creates give false warnings until issue #41 is closed |
| `UMP010101` | Characters in a line | `umpire.UMP010101.max` |
| `UMP010102` | Lines in a method | `umpire.UMP010102.max` |
| `UMP010103` | Lines in a file | `umpire.UMP010103.max` |
| `UMP010104` | One top-level type in a file | `umpire.UMP010104.allow_same_name` |
| `UMP010105` | Member order | `umpire.UMP010105.kind_order`, `access_order`, `static_first` |
| `UMP010106` | No comments | |
| `UMP010107` | No base call in a definition level | |

A rule with a maximum inherits `LimitRule`, which reads the option `max`. In `kind_order` and `access_order`, a name that the list does not have comes after the names of the list.

A rule key wins over a global key, for example `umpire.UMP010201.check_responses` over `umpire.check_responses`. A global key, for example `umpire.max`, applies to each rule that reads the key and has no rule key of its own, also when the rule has a default. In a config file line, a semicolon starts a comment, so a list option uses commas between its items.

The code check skips each rule that the compiler turns off in each file (`RuleSuppression`), because Roslyn skips an analyzer only when all of its IDs are off. If it cannot tell that a rule is off, the rule runs, and Roslyn drops its diagnostics.

| Test | Checks |
|---|---|
| `FormattingRuleTests` | Each format rule and its options, on small sources, through the analyzer entry |
| `FormattingBuildTests` | The build of the Umpire packages, on the built fixture `tests/Fixtures/Built/Formatting`: each rule gives a warning, the build passes, and the migrations give no warning |
| `RuleOptionTests` | `UMP010001` |
| `RuleValueOwnerTests` | Each option of each rule has a valid default. The package files have no option value. Each key has a rule. The general files have no `UMP` key. No key is a definition option |

The analyzer tests read both analyzer package files, without the severity lines. A test config overrides a value, because each package file has `global_level = -1`.

EF Core writes the files in `Infrastructure/Migrations/`. The package `Umpire` marks them as generated code (`Umpire.Migrations.globalconfig` in `obj/`), so no rule checks them.

## Architecture: the rule engine

The rule engine binds each type of the app to a part of the VSA definition. Its check gives `UMP020303` (a type that does not have the trait of an `Are` rule). The export of the model gives the warnings `UMP020205` and `UMP020206`. No check examines the use rules, the counts, the matches, the names, the type places and the block places. The package `Umpire` runs it (from the package `Umpire.Engine`) after each build of the host project. A test project does not check the architecture. See `architecture-engine.md` for the definition API, the binding and app rules. A consumer changes the severity of a `UMP02xxxx` code in the `.umpireconfig` file of its block, with the key `umpire.<code>.severity`, the same key as for the analyzers.

### Counts and matches

The VSA definition has these count and match lines. No check examines them. S1 to S3 are in `Slice.Rules`, so each one has an implicit `Under<Slice>()`. M1 is in `VsaDefinition.Rules` (see "Counts and matches" in `architecture-engine.md`):

| ID | Rule | Line | Code |
|---|---|---|---|
| S1 | A slice has at least one handler or hook | `For<Slice>().Has<Handler>(Depth.Self).AtLeast(1)` | Not checked |
| S2 | The handlers of one slice are of one kind. A hook is a kind | `For<Slice>().Has<Handler>(Depth.Self).OfOneKind()`. It counts 4 kinds: `Requests.Handlers`, `Events.Handlers`, `Commands.Handlers`, `Hooks` | Not checked |
| S3a | A request handler handles a request of its own slice | `part.Add<Requests.Handlers>().Takes<Requests.Contracts>().InSame<Slice>()` in `Slice.Define` | Not checked |
| S3b | Each request and each response of a feature has exactly one handler | `For<Requests.Contracts>().Has<Requests.Handlers>(Depth.Self).Exactly(1)` | Not checked |
| S3c, S3d | The same two lines for the commands | `Commands.Handlers`, `Commands.Contracts` | Not checked |
| M1 | Each module has exactly one module class | `For<Module>(Depth.Self).HasTypes<Umpire.Kernels.Module>().Exactly(1)`, in the record `Module` | The host at startup, for two module classes |

An event has zero or more handlers, so it has no line. S3d counts `Commands.Handlers` with `Depth.Self`, so a hook does not count. A command result follows its command, so it does not count. S3a-d are slice rules (implicit `Under<Slice>()`), so they do not check a plugin module: a plugin has no slice, and its base commands have no handler. So a plugin request with two handlers, or a plugin command with no handler, gives no finding.

The hooks have one part with no message kind: `Hooks` (`BeforeHook<>`, `AfterHook<>`), because a hook base fits each message kind. The part has `NameEndsWith("Hook")`, so the name of a hook ends with `Hook`. A hook uses each handler part (`Hooks.Uses<Handler>()`). In a slice, the part `Hooks` is a sibling of the handler parts in the slice folder. In a plugin module, the part `Hooks` has its own folder `Hooks/`. The folder `Commands/` is the part `Commands`, and its role parts `Commands.Contracts` and `Commands.Handlers` are its children in the same folder (`InParentFolder()`). Each role part binds by its base type. The events and the requests have the same form. In the kernel, each kind folder is one part (`Requests`, `Events`, `Commands`) with no role parts, because the kernel drops the base types of its parts.

A validator (`Validator<T>`) in a slice is the optional part `Slice.Validators`, next to the handler. No part uses it: the pipeline finds it by type. It uses the kernel and plugin handlers and contracts, the contracts of its own slice, `Slice.Shared` of its feature, `Domain` (internal) and `Domain.Shared`. It does not use the infrastructure or the contracts of another slice. It is not a handler, so S1 and S2 do not count it.

`Slices/Shared/` is the part `Slice.Shared`, not a slice, so S1, S2 and S3 do not count it. It has the uses of a slice contract, and the slices and the presenters of its own feature use it.

## Unit: `VsaUnitTest`

The test starts the app on a `LocalHost`, with no HTTP and no database. `Handle` sends a request with `host.SendAsync(request)`, so the request goes through the operation of the app, its pipeline and its validators. A host does not expose a command, so `Send` runs the command handler with the services of the started app.

```mermaid
flowchart LR
    T[Test] -->|Handle| L[UnitTestApp on LocalHost]
    L --> O[Operation of the request]
    O --> H[Request handler]
    T -->|Send| C[Command handler]
    C --> S[Services of the app]
```

The app of a test is `UnitTestApp<VsaKernel>`, an `App<VsaKernel>` that runs on a `UnitTestHost`, and `UnitTestHost` is a `LocalHost`. The class has an open kernel, so the rule engine does not count it as a check entry of `Umpire.Testing`. Before each test, the base makes new test services with the default fakes and calls `Configure`. At the first `Handle`, `Send`, `Provider`, `Events` or `Repository` call, the base starts the app. The composition installs the core, the kernel and the modules, then the test services. A test service replaces each service of the app with the same service type. An open generic test service, for example `IRepository<,>`, also replaces each closed form of it. After each test, the base stops the app. `LocalHost` makes one scope for each request, so a test reads a singleton from `Provider`, not a scoped service of the request.

`Modules` gives the modules of the app. The default is `ScannedModules`: the modules in the DLLs of the test output, with no test assembly. A test class that must use other modules overrides it, for example `new FixedModules(new GoodModule())`.

```csharp
public sealed class CreateNotePublisherTests : VsaUnitTest {
    IBus bus = null!;

    protected override void Configure(IServiceCollection services) {
        bus = Mock<IBus>();
        bus.Publish(Arg.Any<NoteCreated>(), Arg.Any<CancellationToken>()).ThrowsAsync(new TimeoutException());
    }

    [Test]
    public void Failure_of_the_publisher_stops_the_request() =>
        Assert.ThrowsAsync<TimeoutException>(() => Handle(new CreateNoteRequest(author, "Title")));
}
```

| Service | Default | Seed or replace |
|---|---|---|
| `IRepository<T, TId>` | `InMemoryRepository<T, TId>` | `Repository<T, TId>().With(...)` |
| The events | `RecordedEvents` (`Events`): the reaction `RecordEvents` records each event one time for each publish. Each handler of each scanned module runs | `Mock<IBus>()` replaces the whole bus. Then `Events` records nothing |
| `ILogger<T>` | Logging with no output | `services.AddLogging(...)` (the test base has ASP.NET Core) |
| Other services | None | `Mock<T>()` |

`Handle` needs the request handler in a module of the app, else the `LocalHost` stops with "does not expose" the request. `Send` finds the one handler in the assembly of the command. If the handler sends other commands, add `Mock<IBus>()` in `Configure`, and give the result of each command.

If the test host cannot make a service of a reaction (for example an event handler), `Publish` gives a fault result, not a throw. If it cannot make a service of a responder (a request or command handler), the exception goes to the caller, unless the pipeline has `ThrowStop.LocalRun`.

The reaction `RecordEvents` makes four differences between a unit test and the app (`tests/Rules.Tests/LampTests.cs`):

| Case | Unit test | App |
|---|---|---|
| An event with no other handler | Success, and the event is recorded | The error `message.no_handler` |
| An event with only a presenter | The event pipeline runs its validators and hooks | No event validator and no event hook run |
| A hook of the scope `EachHandler` | It runs one more time, around `RecordEvents` | It runs one time |
| A reject, a before hook | A rejected event is not recorded. The record holds the message after the before hooks | Not applicable |

Add or replace services before the app starts. After the start, the test services are read-only, and a change fails.

## Add a rule

Use a library first: the built-in .NET analyzers, Roslyn or NUnit. Tests use NUnit, so they also run in Unity.

1. If a built-in .NET rule does the check, set its severity in the root `.editorconfig`. This is the style of this repository only: the Umpire packages ship no native style, and a consumer sets its own.
2. If one file or one type shows the problem, write a rule of the code check operation of the engine: a class in `src/engine/App/Features/CodeCheck/Slices/CheckCode/` on a group base, `VsaRule` (group `02`) for a VSA rule, `KernelRule` (group `01`) for a rule about any code. The code check finds and runs it (`CodeRule.All`), and the analyzer entry reports its findings. The rule sets only its `Number` (the next free number of its group, never the number of a retired ID), its `Title` and its `Message`, and it overrides `Check(CodeFile, RuleOptions)` or `Check(CodeType, RuleOptions)`. The base makes the ID: `UMP01` + group + number. If the rule needs a fact that the compile job does not have, add it to the compile facts (`App/Plugins/Facts/Domain/Shared/Compile/`) and read it in the analyzer entry (`src/engine/Entries/Analyzer/Facts/`): the entry gives the facts, and the engine checks them. Each value that a rule uses (a limit, a list, an order) is an option: list it in `Options` with its default, for example `RuleOption.Number(MaxKey, 120)`, and read it from the `RuleOptions` of `Check`. A consumer changes a value in `.umpireconfig`. An option with no default and no value gives `UMP010001`, and so does a value that is not valid. A rule with a maximum inherits `LimitRule` and sets `DefaultMax`. A `KernelRule` is about any code. A `VsaRule` runs in each compilation that selects the VSA pack, the framework code too.
3. Else change the rules of the VSA definition (`src/packs/Vsa/Definition/VsaDefinition.cs`). Add a use rule (`Uses`, `Denies`), a count (`Has<T>()`, or `HasTypes<T>()` for the types that inherit a runtime type), a match (`Takes<T>()` or `TakenBy<T>()` on a part in `Define`), a trait (`Are<T>()`), a type place (`Type<T>().OnlyIn<S>()`: disabled, the export writes no place rules, see F12 in `docs/t3-findings.md`) or a name (`NameEndsWith`, `NameStartsWith`, `NamedAfterGroup` in `Define`). The rule engine checks only the trait rules (`UMP020303`). No check examines the other rule forms. A new kind of engine finding is a model rule in `src/engine/App/Features/Model/Domain/Rules/` (`AreCheck`, `DataCheck`): a class on `ArchCheck`, with its code in `RuleCodes` (a rule finding) or `DataCodes` (a data finding) and a `Code` with its own title in `Codes`. `ModelModule` finds each `ArchCheck` class of the assembly and registers it. `DataCheck` and `AreCheck` run first, then the others by name. See `docs/architecture-engine.md`.
4. Write a message that gives what is wrong, the type names, and the fix.
5. Add tests in `tests/Rules.Tests/`. For a code rule, use the Roslyn analyzer test library on the analyzer entry (`AnalyzerTests.cs`). For the architecture engine, add a case to `tests/Architecture.Tests/` with the fixture apps in `tests/Fixtures/Architecture/`.
6. Add the rule to the table in this file.
