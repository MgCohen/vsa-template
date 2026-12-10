# Check model

The check model is the check side of the K3 decision (#293). It is a part of the engine core: the feature module `src/engine/App/Features/Model/`. The build job checks with it after each build (ExportModel, then CheckBlock). The names and the packages of the check model are working names (K4, K6).

```mermaid
flowchart LR
    D["State/Definitions/"] --> M[architecture]
    S["State/Facts/: one facts file per assembly"] --> M
    B[".umpireconfig, project files"] --> M
    M --> A[analyzer: each type]
    M --> C[check job --model: all types]
    A -->|saves| S
    A --> R[report]
    C --> R
```

## Projects

The check model keeps the namespace `Umpire.CheckModel`, so the analyzer uses the same names, and the queries keep `Umpire.Architecture`: they are the exceptions to the namespace rule.

| Part | Folder | Contains |
|---|---|---|
| Facts file facts | `src/engine/App/Plugins/Facts/Domain/Shared/ProjectFacts/` | The records of a facts file, `TypeName`, `FileMark`, `BlockPath`, the file records (`FactsDocument`, `FactsId`, `FactsEntry`), `FactsWriter`, which copies the rows of `ProjectFacts` into a facts document, and `FactsRows`, the builder that the analyzer fills from the symbols to make the rows: the published domain of the Facts plugin, because the analyzer entry makes them. Namespace `Umpire.CheckModel` |
| Model domain | `src/engine/App/Features/Model/Domain/` | The definition data, the check config (`CheckConfig`), the architecture, the report and the model rules (`Rules/`, run by `ModelCheck`). No file I/O: the architecture asks `IFileState` if a file is current or if the block has new source files. Namespace `Umpire.CheckModel` |
| State files | `src/engine/App/Features/Model/Infrastructure/Files/` | The file I/O of the check model: `StateFiles` (the one reader of `State/`, and the clean step), `StateModel` (the architecture of a block from `State/` and `.umpireconfig`), `FactsTarget` (with `FactsScope`), `FactsCache`, `SourceFiles`, `DiskState` (the `IFileState` of the disk) `StateCheck` (it loads the state and runs `ModelCheck` for each target), `FactsText` (the read and the write of the facts JSON, with System.Text.Json) and `FactsFile` (the reader and the writer of a facts file, through `SafeFile`). `DiskFiles` (Facts `Infrastructure/`) makes the marks and the hashes of the files. Namespace `Umpire.CheckModel` |
| Export | `src/engine/App/Features/Model/Domain/Export/` and `src/engine/App/Features/Model/Infrastructure/Export/` | The definition file and the path prefix of the library facts (`LibraryExport.MappedRoot`). The analyzer makes the library rows (`IModelFacts.Library`). Namespace `Umpire.CheckModel.Export`. The code that reads the definition API (`DefinitionExport`) and the writer of the definition file (`DefinitionFile`, public) are in `Infrastructure/` |
| ExportModel operation | `src/engine/App/Features/Model/Slices/ExportModel/` | Writes the definition files in the build job and the check job |
| CheckBlock operation | `src/engine/App/Features/Model/Slices/CheckBlock/` | Checks all types from the state, after ExportModel or with `jobs check --model true` |
| Compile load | `src/engine/App/Features/Model/Infrastructure/` | `ArchitectureLoader` (the architecture of a compile project from `State/`), `CompileLoad` (its result) and `CompileChecks` (one load for each project, and the compile checks of one type) |
| CheckCompilation operation | `src/engine/App/Features/Model/Slices/CheckCompilation/` | The checks of each type in a compile (the compile job) |
| SaveFacts operation | `src/engine/App/Features/Model/Slices/SaveFacts/` | Writes the facts file of the project at the end of a compile (the compile job) |
| Analyzer entry | `src/engine/Entries/Analyzer/` | The facts from symbols (`Facts/`, `CompileFacts`). It sends the compile job |

The model domain is generic: no part of it knows a slice or a feature. The domain uses no Roslyn and no package, so the compiler can load the engine core for the analyzer. No part is a package.

## Saved files

A build writes the check state to `State/` at the root of the app (see "State files" in `architecture-engine.md`). The root `.umpireconfig` gives the folder with `umpire.paths.state` (default `State`, relative to that file). The option `--state` of a job gives another folder for one run.

The stages, the records, the versions and the write rules of `State/` are in [data-model.md](data-model.md).

The check config (mode, severities, folder aliases, ignored folders, inner blocks, input files) is not a file. The check makes it from `.umpireconfig` and the project files at each run. The facts of an `External` DLL are its library facts: `<Assembly>.facts.json` next to the DLL. An app DLL with no facts file is not checked.

### Definition data

The definition data holds no compiled data: no use pairs, no generated rules and no generated counts. `Parts.Of` makes the parts of the architecture from the file at each run.

The reader gets each option from the first level that sets it: the rule entry, the part, the concept, the architecture, then `PartOptions.BuiltIn`. The `.umpireconfig` file is not a level.

The reader gets the base types of each concept from an `IConceptChains`. Thus a rule of a base concept applies to the parts of its derived concepts. The check reads the chains from the facts files in `State/Facts/`, then from the library facts that the engine ships, then from the definition that the job loaded (the build job) or from the compilation (the analyzer). A concept with no chain gives a `UMP030802` warning "no facts of concept X", and it matches only itself. The analyzer does not check the types of a project if a concept has no chain (`UMP030807`, info). The build job checks them.

Each rule form of the definition API has a form as data. A trait is data of `TypeTag` names: each trait of the definition API gives its terms (`Trait.Terms`, a `TraitTerm` of `Umpire.Architecture`), and the export writes them. A new trait gives its terms, or it does not compile. If the trait needs a new type fact, add a `TypeTag` record and write it in the facts.

### Facts file

The facts have no line, no member and no file hash. The check finds the line of a finding in the source file (`IFileState.Find`). The known gaps are in [t3-findings.md](t3-findings.md).

The facts of a type are complete: a check reads a source file only to find the line of a finding. A partial type is one entry with the path of each written file. The facts file does not have the part of a type or a rule, so a changed rule needs no compile.

## App model and model rules

`StateModel.Load(state, input)` makes the architecture (`Architecture`) of one block. Nothing saves the result.

```mermaid
flowchart LR
    I["Inputs: Sources, Config, Definition, Facts"] --> T[merged Types]
    T --> C[concept chains]
    I --> R[resolved definition]
    C --> R
    R --> P[placement of each type]
    T --> P
    P --> M["Map: instances, helpers, neighbors, conflicts"]
    T --> N["Types (ArchType)"]
```

The members of the Architecture are in "Architecture" in [data-model.md](data-model.md).

Merge rule of the types:

| Case | Result |
|---|---|
| One entry has more data (files, then relations, then a name only) | That entry wins |
| A field is empty in one entry and has a value in the other | The merged entry has the value |
| The base type has two different values | The first entry wins. `DataCheck` gives `UMP030803`: one facts file is old |

The load reads the definition data. It expands each rule of a base concept to the parts of its sub concepts. The chain of a concept comes first from the bridge (`StateFiles.Bridge`, see F21 in [t3-findings.md](t3-findings.md)), if the job gives one, because it is exact. Else it comes from the base relations of the merged types, then from the library facts that the engine ships. The merged types are found by full name and assembly first, then by full name only. A concept with no chain matches only itself and gives `UMP030802`.

A type gets its part from its file. A partial type is one type with one binding. A type with no part of its own in a shared folder gets the part of the type that uses it. A type that fits two parts in one folder is a `SharedFolder` conflict (`UMP030808`, a warning). The findings are in the report of the check run, not in the architecture.

| Model rule | Findings |
|---|---|
| `AreCheck` | `UMP020303` |
| `DataCheck` | `UMP030802`, `UMP030803`, `UMP030808`, all saved data. Full check only |

Each model rule is an `ArchCheck`. It declares its codes in `Codes`: a `Code` has the id and its own title. `OnCompile` is false for a check that runs only in the full check. `Check(input, report)` checks all types. `Check(type, input, report)` checks one type in the compile. `AreCheck` overrides both methods and calls the second for each type of `input.Model.Types`. `ModelModule` finds each `ArchCheck` class of the assembly and registers it: `DataCheck` and `AreCheck` run first, then the others by name. `ArchCheck.Run` runs the checks. A report that did not run to its end has `Succeeded` false and a reason. A report with findings can succeed.

## Trust

A finding is an error only if each fact that decides it is current (`Trust`). If one fact is old or missing, the finding is a warning, in the analyzer and in the check job.

| Finding | Facts that decide it |
|---|---|
| Each finding | The definition file and the check config |
| Trait | The projects of the type, of its bases, of the types that share its folder |

A saved project is current if no source file of the project is newer than its facts file, and each source file is in a facts file. MSBuild compiles a project again when the API of a referenced project changes, and the analyzer then writes its facts again. A compile with the same facts touches the facts file. A type that the model does not find in a project of the model is not current.

| Data | Mark |
|---|---|
| Facts file | The write time of the facts file |
| Library | The hash and the time of its DLL or of its library file |
| Definition file | The source files of the definition project: the facts file with all its files in `<block>/Definition/`. A file that is newer than that facts file is not current. The definition file is not current if a source file or the project file of the definition project is newer. With no definition project: the definition file |
| Check config | The input files (`.umpireconfig`, the project and config files). The check makes these marks at each run, so they are always current |

A changed definition file is not current (`UMP030803`). The definition file is old when a source file or the project file of the definition project is newer than it. A rebuild with no source change touches the facts files, but it does not make the definition file old. A deleted or moved source file and a change in a referenced project or package are not seen before the build job writes the definition file again (F72). Thus the compile of a changed definition has no architecture error and does not stop the job that writes the files.

## Analyzer

The analyzer entry of the engine sends the compile job. The CheckCompilation and SaveFacts operations do the work:

1. At the start the engine finds `State/` from the nearest `.umpireconfig` and asks the entry for the declarations of its project (`ModelSource`). `ArchitectureLoader` loads the architecture with them.
2. For each type the entry gives the name. `CompileChecks` runs each check with `OnCompile` on that type only, with `Check(type, input, report)`. A type of another project gets no check.
3. At the end the SaveFacts operation writes `State/Facts/<Assembly>.facts.json` of the project.

It writes only in a compiler process (`csc`, `VBCSCompiler`), and not with `DesignTimeBuild` or a compile error. `UmpireSaveFacts` selects another answer for one run. The compile does steps 1 and 2 when `State/Definitions/` has the definition of the block and `UmpireCheck` is not `false`, in an editor and in a build. In the first build of a block it only writes the facts, because the build job writes the definition file after the compile. The analyzer writes a facts file only for a compilation that obeys the two rules below (`FactsScope`). Reason: a Unity project has many package assemblies, and their facts files are large.

- The compilation is an Umpire assembly (`Umpire` or `Umpire.*`), or it references one.
- No source folder of the compilation is in an ignored folder of the block: `umpire.check.ignored_folders` of the nearest `.umpireconfig`, and `Library/` and `Packages/`.

The `notCompiled` list of a facts file leaves out the files in the ignored folders.

An editor compile reads `State/` of the last build (`ArchitectureLoader.Load`):

| Case | Result |
|---|---|
| The project file is directly in the block folder, or the project has no project file (Unity) | The compile checks the types |
| The project file is in a folder below the block folder | No check: `State/` does not tell which projects belong to an inner block |
| `State/Definitions/` has no file for the selected architecture (for example the first build) | No check |
| A type with no source path, or a use of a type that no facts file has | Not placed: the compile reads no DLL |

The analyzer finds `.umpireconfig` with a search up from the source folders of the compile. It needs no MSBuild property, so it works in Unity too. The MSBuild values `TargetFrameworks` and `MSBuildProjectFullPath` are optional extras: the first gives the TFM suffix, the second gives `projectFile`.

In source mode, the compile of each `Umpire.*` project saves its facts next to its DLL (`UmpireLibrary`), with the source paths under `/_/`. The pack of each bundle runs the job `jobs bundle` after these projects (`UmpireBundleFacts` in `src/packages/Directory.Build.targets`): it merges their facts into one `<Bundle>.facts.json` for each bundle DLL, in the obj folder of the bundle. A build does not run it, and git holds no bundle facts. Pack the packages with the pack solution (`dotnet run solution.cs -- pack <file> src`, then `dotnet pack <file>`), as `tests/Shared/LocalFeed.cs` and CI do: it restores each project that the merge builds. Each bundle package ships its file next to its DLL (`lib/<tfm>/`), and the build of a consumer copies it into the bin (`_UmpireCopyBundleFacts`). No bundle compiles twice.

| Code | Meaning |
|---|---|
| `UMP030801` | The model cannot load, or the job failed |
| `UMP030802` | A facts file is missing or not valid |
| `UMP030803` | A facts file, a library, the definition or the block file is old |
| `UMP030804` | The facts file is not saved |
| `UMP030805` | The check is not complete |
| `UMP030806` | Two projects have the same assembly name, so the facts file is not saved (an error) |
| `UMP030807` | The compile saves no facts file by design: the compilation does not use Umpire, or all its source folders are in ignored folders (an info) |
| `UMP030808` | A type fits two parts that share one folder. Give each part a different type (a warning) |
| `UMP030809` | The job did not check a block: the block has no `State/` folder, or `State/` has no facts of its projects (a warning in each mode) |
| `UMP030810` | A definition file in `State/Definitions/` has another version, so the check does not use it. Build its block again, or delete the file (a warning) |

The package `Umpire` puts these codes and all rule codes in `WarningsNotAsErrors` (`src/packages/Umpire/build/Umpire.Codes.props`), so `TreatWarningsAsErrors` makes no error of a warning.

## Check job with the model

`umpire-engine jobs check --model true --project <block folder> --bin <folder> [--block <block folder>] [--state <State folder>] [--mode Error|Warn]` checks all types with no compile (the CheckBlock operation, group `08`). It reads `State/` of the root config, or the `--state` folder. Its lines are the lines of the engine report: `file(line,col): error|warning CODE: text`. The mode comes from `umpire.check.mode` in `.umpireconfig`, and `--mode` wins over it. The default is `Warn`: each error is a warning. The job writes the findings file as the other jobs do: to the `--findings` path, else to `findings.sarif` in `--bin`.

| Exit code | Meaning |
|---|---|
| 0 | The check has no error |
| 1 | The check has an error |

A check that does not come to its end gives `UMP030801`: a warning in the mode `Warn`, else an error.

## Compile facts and DLL facts

The model gets the type facts of a project from one of two sources. `Rules.Tests/SeverityBuildTests` checks that the type check of the compile and the check of the build job give the same findings on one `State/`.

| Source | Made by | Used for |
|---|---|---|
| Compile facts | The analyzer entry, at the end of each compile | Each project of a build |
| Library facts | `<Assembly>.facts.json` next to the DLL (`StateInput.Bin`) | Each `External` DLL that is not a project of the block |

The findings of the model rules, the diagnostics of the analyzer and the severities are the same on the two sources. The texts are the same. These facts differ:

| Topic | DLL facts | Compile facts |
|---|---|---|
| Place of a use | Line of the sequence point of the use | Line and column of the use |
| Place of a type | First method body | Type name |
| Razor view | `_razor.g.cs` path | `.razor` file |
| `nameof`, constants, enum values | Not a use | A use |
| Written type arguments | Not always a use | A use |
| Type only in compiler output | A use | Not a use |
| Deconstruct of a generic type | Not an exposure | An exposure |

"Type only in compiler output" is the array of a `params` call, the type of a default argument, the result type of an `await` and the `Dispose` call of a `using`.

## Limits

- `[field: X]` on an event with no accessors is not a fact: the compiler API does not give the field.
- A file that another process adds between the start of a build and the start of the compile is not a new file until the next compile.
- A facts file lists the source files of its project folder that the compile does not read. A new excluded file lowers findings until that project compiles. A folder with its own project and no facts file is not examined.
- A definition helper outside the definition folder has no mark.
- A reference that is not in the model, for example a package with no library file, has no mark.
- The caller selects the DLL path of a mark. A path in `bin` is absent after a clean, and then the findings of that build are warnings.

## Open questions

- What writes the library facts of a package (`Umpire.dll`) for a host with no engine, for example Unity?
- A facts file has about 7 KB for each type. Is a name table necessary?
- A missing facts file gives a warning only in a project that references the missing project. Must each project of the block give it?
- Does a `nameof`, a constant or an enum value of a denied type break a use rule?
