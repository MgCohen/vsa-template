# Check model

The check model is the check side of the K3 decision (#293). It is a part of the engine core: the feature module `src/engine/App/Features/Model/`. The build job checks with it after each build (ExportModel, then CheckModel). The names and the packages of the check model are working names (K4, K6).

```mermaid
flowchart LR
    D["State/Architectures/"] --> M[app model]
    S["State/Snapshots/: one snapshot per assembly"] --> M
    B[".umpireconfig, project files"] --> M
    M --> A[analyzer: each type]
    M --> C[check job --model: all types]
    A -->|saves| S
    A --> R[report]
    C --> R
```

## Projects

| Part | Folder | Contains |
|---|---|---|
| Snapshot facts | `src/engine/App/Plugins/Facts/Domain/Shared/Snapshot/` | The records of a snapshot, `TypeName`, `FileMark`, `BlockPath`, the v5 file records (`FactsDocument`, `FactsEntry`, `FactsRelation`, `FactsTags`) and the JSON writer (`FactsWriter`): the published domain of the Facts plugin, because the analyzer entry makes them. Namespace `Umpire.CheckModel` |
| Model domain | `src/engine/App/Features/Model/Domain/` | The definition data, the block settings, the app model, the report, the JSON reader (`SnapshotText.Read`) and the model rules (`Rules/`, run by `ModelCheck`). No file I/O: the app model asks `IFileState` if a file is current or if the block has new source files. Namespace `Umpire.CheckModel` |
| State files | `src/engine/App/Features/Model/Infrastructure/Files/` | The file I/O of the check model: `StateFiles` (the one reader of `State/`, and the clean step), `StateModel` (the app model of a block from `State/` and `.umpireconfig`), `StateFile`, `SnapshotTarget` (with `SnapshotScope`), `SnapshotCache`, `SourceFiles`, `DiskState` (the `IFileState` of the disk) and `StateCheck` (it loads the state and runs `ModelCheck` for each target). `StateFolder`, `AppModels` and `SnapshotLoad` read and write only the fixture format of the unit tests. `DiskFiles` (Facts `Infrastructure/`) makes the marks and the hashes of the files. Namespace `Umpire.CheckModel` |
| Export | `src/engine/App/Features/Model/Domain/Export/` and `src/engine/App/Features/Model/Infrastructure/Export/` | The architecture file and the block settings. Namespace `Umpire.CheckModel.Export`. The code that reads the definition API (`DefinitionExport`, `TraitExport`), the writer of the architecture file (`ArchitectureFile`, public) and the block settings (`BlockExport`, `BlockInput`) are in `Infrastructure/` |
| ExportModel operation | `src/engine/App/Features/Model/Slices/ExportModel/` | Writes the architecture files in the build job and the check job |
| CheckModel operation | `src/engine/App/Features/Model/Slices/CheckModel/` | Checks all types from the state, after ExportModel or with `jobs check --model true` |
| CheckTypes operation | `src/engine/App/Features/Model/Slices/CheckTypes/` | The checks of each type in a compile (the compile job) |
| DLL snapshots | `src/engine/App/Features/Model/Infrastructure/DllSnapshots.cs` | The library facts of an `External` DLL from the DLL facts of the Facts plugin (`DllSource`) |
| Analyzer entry | `src/engine/Entries/Analyzer/` | The facts from symbols (`Facts/`, `ProjectFacts`). It sends the compile job |

The model domain is generic: no part of it knows a slice or a feature. The domain uses no Roslyn and no package, so the compiler can load the engine core for the analyzer. No part is a package.

## Saved files

A build writes the check state to `State/` at the root of the app (see "State files" in `architecture-engine.md`). The root `.umpireconfig` gives the folder with `umpire.paths.state` (default `State`, relative to that file). The option `--state` of a job gives another folder for one run.

| File | Contains | Only writer |
|---|---|---|
| `Architectures/<FullTypeName>.architecture.json` | Parts, rules, names, places, `sources`, `kernel` | ExportModel of `jobs build` (`DefinitionExport`, `ArchitectureFile.Write`) |
| `Snapshots/<Assembly>.snapshot.json` | The facts of a project (version 5): `types`, and the top fields `project`, `root`, `block`, `projectFile`, `target`, `notCompiled` | The analyzer, at the end of a compile |
| `Stamps/` | The block stamps and the run stamp | The check |

The block settings (block folder, projects, inner blocks, severities, mode, marks) are not a file. The check makes them from `.umpireconfig` and the project files at each run. The facts of an `External` DLL (`DllSnapshots`) stay in memory for one job. An app DLL with no snapshot is not checked.

A writer does not write a file again if only its date is different. A writer leaves out an empty list and a value that is false. A reader fails on an unknown field, another missing field or another format.

### Architecture file

`DefinitionExport` writes the resolved definition (`ResolvedArchitecture.Compiled`), and `Decisions` gives the same decision for each pair of parts. The file has no ID and no rule text: a part is its place in the part tree, a concept or a type is its full name and its assembly, and each rule is its terms. The text of a rule comes from the terms. Each rule form of the definition API has a form as data. A new trait needs a line in `TraitKind`, `TraitExport` and `TraitFit`, and the export fails until then.

### Snapshot

| Level | Contains |
|---|---|
| Facts file | `version` 5, `project`, the T1 top fields, `filesWithNoType`, one `types` list |
| Type entry | `local`, `name`, `assembly`, `paths` (written files only), `tags`, `relations` |
| Tags | Kind, access, `abstract`, `static`, `sealed`, `record`, `partial`, `readonly`, `ref`, `mutable` |
| Relation | `type` (`base`, `implements`, `expose`, `attribute`, `member-attribute`, `use`), `target` and `args` as indexes into `types`, `access` of `expose` |
| Outside entry | `local` false. A `base` relation when the type is in the base chain of a local type |

The facts have no line, no member and no file hash. The check finds the line of a finding in the source file (`Rules.PositionOf`). The writer sorts the types by name and assembly, and the relations by kind and target, and writes LF with no BOM. The known gaps are in [t3-findings.md](t3-findings.md).

The facts of a type are complete: a check reads a source file only to find the line of a finding. A partial type is one entry with the path of each written file. The snapshot does not have the part of a type or a rule, so a changed rule needs no compile.

## App model and model rules

`StateModel.Load(state, input)` joins the architecture file and the snapshots, and nothing saves the result. A type gets its part from its file. A type with no part of its own in a shared folder gets the part of the type that uses it.

| Model rule | Findings |
|---|---|
| `LocationCheck` | `UMP020201`, `UMP020202` |
| `ContentCheck` | `UMP020204`, `UMP020303` |
| `ReferenceCheck` | `UMP020101`, `UMP020102`, `UMP020301`, `UMP020302`, `UMP020304` |
| `BlockPlaceCheck` | `UMP020401`, `UMP020402`, all types only. It gets the folders of each block place and of each inner block from the fact source `BlockFolderSource` (`BlockFolders`), so it reads no folder |
| `DataCheck` | `UMP030802`, `UMP030803`, all saved data |

A model rule gets the app model, the types and the report. A report that did not run to its end has `Succeeded` false and a reason. A report with findings can succeed.

## Trust

A finding is an error only if each fact that decides it is current (`Trust`). If one fact is old or missing, the finding is a warning, in the analyzer and in the check job.

| Finding | Facts that decide it |
|---|---|
| Each finding | The architecture file and the block settings |
| Place, name, trait, type place | The projects of the type, of its bases, of the types that share its folder |
| Use | The same, for the type and the used type |
| Exposure | Also the types of the bases and of the members |
| Match | Also the base arguments |
| Count, block place | All saved data and all config files |

A saved project is current if no source file of the project is newer than its facts file, and each source file is in a facts file. MSBuild compiles a project again when the API of a referenced project changes, and the analyzer then writes its facts again. A compile with the same facts touches the facts file. A type that the model does not find in a project of the model is not current.

| Data | Mark |
|---|---|
| Snapshot | The write time of the facts file |
| Library | The hash and the time of its DLL or of its library file |
| Architecture file | The `sources`: the path and the hash of each definition file. For a package definition: the definition DLL |
| Block settings | The input files (`.umpireconfig`, the project and config files). The check makes these marks at each run, so they are always current |

An architecture file with no `sources` is not current (`UMP030803`). Thus the compile of a changed definition has no architecture error and does not stop the job that writes the files. A count in the analyzer is a warning if the block has many projects, because a file that is not compiled is in no snapshot.

## Analyzer

The analyzer entry of the engine sends the compile job, and the CheckTypes operation does the work:

1. At the start the engine finds `State/` from the nearest `.umpireconfig` and asks the entry for the declarations of its project (`ModelSource`). It loads the app model with them.
2. For each type the entry gives the name, and the engine runs the three checks with the references of that type.
3. At the end the engine writes `State/Snapshots/<Assembly>.snapshot.json` of the project.

It writes only in a compiler process (`csc`, `VBCSCompiler`), and not with `DesignTimeBuild` or a compile error. `UmpireSaveSnapshot` selects another answer for one run. The compile does steps 1 and 2 only in an editor. In a build it only writes, with no definition, and the build job gives the findings. The analyzer writes a snapshot only for a compilation that obeys the two rules below (`SnapshotScope`). Reason: a Unity project has many package assemblies, and their snapshots are large.

- The compilation is an Umpire assembly (`Umpire` or `Umpire.*`), or it references one.
- No source folder of the compilation is in an ignored folder of the block: `umpire.check.ignored_folders` of the nearest `.umpireconfig`, and `Library/` and `Packages/`.

The `notCompiled` list of a snapshot leaves out the files in the ignored folders.

An editor compile reads `State/` of the last build (`ModelRun.Load`):

| Case | Result |
|---|---|
| The project file is directly in the block folder, or the project has no project file (Unity) | The compile checks the types |
| The project file is in a folder below the block folder | No check: `State/` does not tell which projects belong to an inner block |
| `State/Architectures/` has no file for the selected architecture (for example the first build) | No check |
| A type with no source path, or a use of a type that no snapshot has | Not placed, and the use is not checked (`IgnoresUnknown`): the compile reads no DLL |

The analyzer finds `.umpireconfig` with a search up from the source folders of the compile. It needs no MSBuild property, so it works in Unity too. The MSBuild values `TargetFrameworks` and `MSBuildProjectFullPath` are optional extras: the first gives the TFM suffix, the second gives `projectFile`.

The package build runs the compile job on the source of each shipped Umpire DLL (`UmpireLibraryPass` in `src/packages/Engine/Umpire.Engine.csproj`). With `UmpireLibrary`, the compile saves the library facts of the DLL, with the source paths under `/_/`. The package `Umpire.Engine` ships them in `tools/net8.0/libraries/`.

| Code | Meaning |
|---|---|
| `UMP030801` | The model cannot load, or the job failed |
| `UMP030802` | A snapshot is missing or not valid |
| `UMP030803` | A snapshot, a library, the definition or the block file is old |
| `UMP030804` | The snapshot is not saved |
| `UMP030805` | The check is not complete |
| `UMP030806` | Two projects have the same assembly name, so the snapshot is not saved (an error) |
| `UMP030807` | The compile saves no snapshot by design: the compilation does not use Umpire, or all its source folders are in ignored folders (an info) |

The package `Umpire` puts these codes and all rule codes in `WarningsNotAsErrors` (`src/packages/Umpire/build/Umpire.Codes.props`), so `TreatWarningsAsErrors` makes no error of a warning.

## Check job with the model

`umpire-engine jobs check --model true --project <block folder> --bin <folder> [--block <block folder>] [--state <State folder>] [--mode Error|Warn]` checks all types with no compile (the CheckModel operation, group `08`). It reads `State/` of the root config, or the `--state` folder. Its lines are the lines of the engine report: `file(line,col): error|warning CODE: text`. The mode comes from `umpire.check.mode` in `.umpireconfig`, and `--mode` wins over it. The default is `Warn`: each error is a warning.

| Exit code | Meaning |
|---|---|
| 0 | The check has no error |
| 1 | The check has an error |

A check that does not come to its end gives `UMP030801`: a warning in the mode `Warn`, else an error.

## Compile facts and DLL facts

The model gets the type facts of a project from one of two sources. `tests/Engine.Tests/Model/Parity` compares them on the fixtures and on the blocks of this repository.

| Source | Made by | Used for |
|---|---|---|
| Compile facts | The analyzer entry, at the end of each compile | Each project of a build |
| DLL facts | `DllSource` of the Facts plugin, in ExportModel | Each `External` DLL that is not a project of the block |

The findings of the model rules, the diagnostics of the analyzer and the severities are the same on the two sources. The texts are the same. These facts differ:

| Topic | DLL facts | Compile facts |
|---|---|---|
| Place of a denied use | Line of the sequence point of the use | Line and column of the use |
| Place of a type | First method body | Type name |
| Razor view | `_razor.g.cs` path | `.razor` file |
| `nameof`, constants, enum values | Not a use | A use |
| Written type arguments | Not always a use | A use |
| Type only in compiler output | A use | Not a use |
| Deconstruct of a generic type | Not an exposure | An exposure |

"Type only in compiler output" is the array of a `params` call, the type of a default argument, the result type of an `await` and the `Dispose` call of a `using`. `FactParity` lists each case.

## Limits

- `[field: X]` on an event with no accessors is not a fact: the compiler API does not give the field.
- A file that another process adds between the start of a build and the start of the compile is not a new file until the next compile.
- A snapshot lists the source files of its project folder that the compile does not read. A new excluded file lowers findings until that project compiles. A folder with its own project and no snapshot is not examined.
- A definition helper outside the definition folder has no mark.
- A reference that is not in the model, for example a package with no library file, has no mark.
- The caller selects the DLL path of a mark. A path in `bin` is absent after a clean, and then the findings of that build are warnings.

## Open questions

- What writes the library facts of a package (`Umpire.dll`) for a host with no engine, for example Unity?
- A snapshot has about 7 KB for each type. Is a name table necessary?
- A missing snapshot gives a warning only in a project that references the missing project. Must each project of the block give it?
- Does a `nameof`, a constant or an enum value of a denied type break a use rule?
