# Check model

The check model is the check side of the K3 decision (#293). It is a part of the engine core: the feature module `src/engine/App/Features/Model/`. The build job checks with it after each build (ExportModel, then CheckModel). The names and the packages of the check model are working names (K4, K6).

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

| Part | Folder | Contains |
|---|---|---|
| Facts file facts | `src/engine/App/Plugins/Facts/Domain/Shared/ProjectFacts/` | The records of a facts file, `TypeName`, `FileMark`, `BlockPath`, the v5 file records (`FactsDocument`, `FactsEntry`, `FactsRelation`, `FactsTags`) and the JSON writer (`FactsWriter`): the published domain of the Facts plugin, because the analyzer entry makes them. Namespace `Umpire.CheckModel` |
| Model domain | `src/engine/App/Features/Model/Domain/` | The definition data, the check config (`CheckConfig`), the architecture, the report, the JSON reader (`FactsText.Read`) and the model rules (`Rules/`, run by `ModelCheck`). No file I/O: the architecture asks `IFileState` if a file is current or if the block has new source files. Namespace `Umpire.CheckModel` |
| State files | `src/engine/App/Features/Model/Infrastructure/Files/` | The file I/O of the check model: `StateFiles` (the one reader of `State/`, and the clean step), `StateModel` (the architecture of a block from `State/` and `.umpireconfig`), `StateFile`, `FactsTarget` (with `FactsScope`), `FactsCache`, `SourceFiles`, `DiskState` (the `IFileState` of the disk) `StateCheck` (it loads the state and runs `ModelCheck` for each target), `FactsFile` (the writer of a facts file), `StampScope` (the inputs of the stamp of a block) and `StampFiles` (the stamp files). `DiskFiles` (Facts `Infrastructure/`) makes the marks and the hashes of the files. Namespace `Umpire.CheckModel` |
| Export | `src/engine/App/Features/Model/Domain/Export/` and `src/engine/App/Features/Model/Infrastructure/Export/` | The definition file and the library facts (`LibraryExport`). Namespace `Umpire.CheckModel.Export`. The code that reads the definition API (`DefinitionExport`, `TraitExport`, `TypeChains`) and the writer of the definition file (`DefinitionFile`, public) are in `Infrastructure/` |
| ExportModel operation | `src/engine/App/Features/Model/Slices/ExportModel/` | Writes the definition files in the build job and the check job |
| CheckModel operation | `src/engine/App/Features/Model/Slices/CheckModel/` | Checks all types from the state, after ExportModel or with `jobs check --model true` |
| CheckTypes operation | `src/engine/App/Features/Model/Slices/CheckTypes/` | The checks of each type in a compile (the compile job) |
| DLL facts files | `src/engine/App/Features/Model/Infrastructure/DllProjectFacts.cs` | The library facts of an `External` DLL from the DLL facts of the Facts plugin (`DllSource`) |
| Analyzer entry | `src/engine/Entries/Analyzer/` | The facts from symbols (`Facts/`, `CompileFacts`). It sends the compile job |

The model domain is generic: no part of it knows a slice or a feature. The domain uses no Roslyn and no package, so the compiler can load the engine core for the analyzer. No part is a package.

## Saved files

A build writes the check state to `State/` at the root of the app (see "State files" in `architecture-engine.md`). The root `.umpireconfig` gives the folder with `umpire.paths.state` (default `State`, relative to that file). The option `--state` of a job gives another folder for one run.

| File | Contains | Only writer |
|---|---|---|
| `Definitions/<FullTypeName>.definition.json` | The definition data (version 3): types, parts, rules and the explicit options of each level | ExportModel of `jobs build` (`DefinitionExport`, `DefinitionFile.Write`) |
| `Facts files/<Assembly>.facts.json` | The facts of a project (version 5): `types`, and the top fields `project`, `root`, `block`, `projectFile`, `target`, `notCompiled` | The analyzer, at the end of a compile |
| `Stamps/` | One stamp for each checked folder (`<path>.stamp`) | The check |

The check config (mode, severities, folder aliases, ignored folders, inner blocks, input files) is not a file. The check makes it from `.umpireconfig` and the project files at each run. The facts of an `External` DLL (`DllProjectFacts`) stay in memory for one job. An app DLL with no facts file is not checked.

A writer does not write a file again if only its date is different. A writer leaves out an empty list and a value that is false. A reader fails on an unknown field, another missing field or another format.

### Definition file

The definition file holds the definition data, version 3. `DefinitionExport` writes it from the definition as the code wrote it. The file holds no compiled data: no use pairs, no generated rules and no generated counts. The reader (`DataResolve`) makes the resolved definition from the file at each run. `Decisions` then gives the same decision for each pair of parts as the definition API.

```json
{"version":3,"name":8,"kernel":31,"modifiers":["closed","sameConcept"],
 "types":[{"name":"Umpire.Architecture.Blocks.App","assembly":"Umpire.Architecture"}],
 "parts":[{"concept":1,"id":"App","tags":["block"],"folder":"App"},
          {"concept":13,"id":"App:{Pack}","tags":["group","block","block-place"],"folder":"Packs"}],
 "rules":[{"selection":{"entries":[{"concept":55}],"filters":[{"type":"under","concept":53}]},
           "verb":{"type":"use","selection":{"entries":[{"concept":41,"modifiers":["internal"]}]}}}]}
```

| Field | Contains |
|---|---|
| `version` | 3. A file of another version is not read. The next build writes it again |
| `name`, `kernel` | Indexes into `types`: the definition type and the `TKernel` of `Definition<TKernel>`. No `kernel` field if the definition has no kernel |
| `modifiers` | The options of the definition (`DefinitionConfig.Defaults`) |
| `types` | Each type that the file names, sorted by name, then by assembly. Each other field names a type by its index. A concept type has the `modifiers` of its `Configure` |
| `folderAliases` | The folder aliases of the code, if the code sets them |
| `parts` | One row for each part, in preorder |
| `rules` | One rule for each statement of the rule book, in the order of the code: the use rules, then the counts, then the traits |

| Part field | Contains |
|---|---|
| `concept`, `id` | The concept and the id of the part: the concept names from the root, with `:` between them, and `{X}` for a group. The id gives the parent of the part |
| `tags` | `group`, `block`, `block-place`, `kernel-root` |
| `modifiers` | The options that `Define` sets on the part, and `requiredType` or `notRequiredType` of an `OfType<T>(required)` |
| `folder` | The folder as the compiler resolved it. No field if the part has no folder |
| `type`, `assembly` | An external part: `"type":"external"` and the assembly of the `External` |
| `types`, `namePattern`, `takenBy`, `matches` | The `OfType` types, the name rule, the `TakenBy<T>` type, and the `Takes` and `TakenBy` matches of the part |

A rule has a `selection` and a `verb`. A selection has `entries` (a concept, with modifiers) and `filters`. The selection holds the filters if all entries have the same filters, else each entry holds its own filters. The verb is `use` (with the modifier `deny` for `Denies`), `count`, `countTypes` or `are`.

| Filter | Meaning |
|---|---|
| `under` | A part filter: the part is in the part tree under the concept |
| `in` | A pair filter: the two types are in the same instance of the group. The modifier `other` gives another instance |

Each tag has the base `ITag` and a role interface (`IModifier`, `IFilter`, `IPartTag`, `ILimit`, `ITraitTag`, `IVerb`). One converter reads and writes each tag. A tag with no data is a word, for example `"closed"`. A tag with data is an object with `type`, for example `{"type":"atLeast","value":3}`.

The reader gets each option from the first level that sets it: the rule entry, the part, the concept, the architecture, then `PartOptions.BuiltIn`. The `.umpireconfig` file is not a level.

The reader gets the base types of each concept from an `IConceptChains`. Thus a rule of a base concept applies to the parts of its derived concepts. The check reads the chains from the facts files in `State/Facts/`, then from the library facts that the engine ships, then from the definition that the job loaded (the build job) or from the compilation (the analyzer). A concept with no chain gives a `UMP030802` warning "no facts of concept X", and it matches only itself. The analyzer does not check the types of a project if a concept has no chain (`UMP030807`, info). The build job checks them.

The writer sorts the types, writes the fields in a fixed order and writes LF with no BOM, so two writes give the same bytes. Each rule form of the definition API has a form as data. A new trait needs a line in `TraitKind`, `TraitExport`, `TraitTag` and `TraitFit`, and the export fails until then.

### Facts file

| Level | Contains |
|---|---|
| Facts file | `version` 5, `project`, the T1 top fields, `filesWithNoType`, one `types` list |
| Type entry | `local`, `name`, `assembly`, `paths` (written files only), `tags`, `relations` |
| Tags | Kind, access, `abstract`, `static`, `sealed`, `record`, `partial`, `readonly`, `ref`, `mutable` |
| Relation | `type` (`base`, `implements`, `expose`, `attribute`, `member-attribute`, `use`), `target` and `args` as indexes into `types`, `access` of `expose` |
| Outside entry | `local` false. A `base` relation when the type is in the base chain of a local type |

The facts have no line, no member and no file hash. The check finds the line of a finding in the source file (`Rules.PositionOf`). The writer sorts the types by name and assembly, and the relations by kind and target, and writes LF with no BOM. The known gaps are in [t3-findings.md](t3-findings.md).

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
    P --> M["Map: Bindings"]
    M --> N[instances and group instances]
```

| Member | Contains |
|---|---|
| `Inputs.Sources` | The source files of the definition project (`Sources.Files`, file marks). With no definition project: the definition file |
| `Inputs.Config` | The check config of `.umpireconfig` as read (`CheckConfig`): mode, severities, folder aliases, ignored folders, inner blocks, input files. `StateInput.Config` replaces it for one load |
| `Inputs.Definition` | The definition data of the definition file, as the code wrote it |
| `Inputs.Facts` | The facts files as read: the own facts files, the referenced facts files of other blocks, the library facts and the other facts files in `State/` |
| `MergedTypes` | One entry (`MergedType`) for each full name and assembly, from all facts files and the types of the definition data |
| `Definition` | The resolved definition |
| `Map.Bindings` | One `TypeBinding` for each type in the block: the part, the type and the files that placed it (no generated file, no file outside the block) |
| `Map.Instances`, `Map.GroupInstances` | The instances (a part and its group values) and the group instances. The map computes them from the bindings |

Merge rule of the types:

| Case | Result |
|---|---|
| One entry has more data (files, then relations, then a name only) | That entry wins |
| A field is empty in one entry and has a value in the other | The merged entry has the value |
| The base type has two different values | The load throws `InvalidOperationException`, and the check stops with the message. Build the projects again |

The load resolves the definition data. It adds the required counts (`DataCounts.Required`) and expands each rule of a base concept to the parts of its sub concepts. The chain of a concept comes first from the bridge (`StateFiles.Bridge`, see F21 in [t3-findings.md](t3-findings.md)), if the job gives one, because it is exact. Else it comes from the base relations of the merged types, then from the library facts that the engine ships. The merged types are found by full name and assembly first, then by full name only. A concept with no chain matches only itself and gives `UMP030802`.

A type gets its part from its file. A partial type is one type with one binding. If the files of a partial type are in two instances, `LocationCheck` gives `UMP020207`. A type with no part of its own in a shared folder gets the part of the type that uses it. The findings are in the report of the check run, not in the architecture.

| Model rule | Findings |
|---|---|
| `LocationCheck` | `UMP020201`, `UMP020202`, `UMP020207` |
| `ContentCheck` | `UMP020204`, `UMP020303` |
| `ReferenceCheck` | `UMP020101`, `UMP020102`, `UMP020301`, `UMP020302`, `UMP020304` |
| `BlockPlaceCheck` | `UMP020401`, `UMP020402`, all types only. It gets the folders of each block place and of each inner block from the fact source `BlockFolderSource` (`BlockFolders`), so it reads no folder |
| `DataCheck` | `UMP030802`, `UMP030803`, all saved data |

A model rule gets the architecture, the types and the report. A report that did not run to its end has `Succeeded` false and a reason. A report with findings can succeed.

## Trust

A finding is an error only if each fact that decides it is current (`Trust`). If one fact is old or missing, the finding is a warning, in the analyzer and in the check job.

| Finding | Facts that decide it |
|---|---|
| Each finding | The definition file and the check config |
| Place, name, trait, type place | The projects of the type, of its bases, of the types that share its folder |
| Use | The same, for the type and the used type |
| Exposure | Also the types of the bases and of the members |
| Match | Also the base arguments |
| Count, block place | All saved data and all config files |

A saved project is current if no source file of the project is newer than its facts file, and each source file is in a facts file. MSBuild compiles a project again when the API of a referenced project changes, and the analyzer then writes its facts again. A compile with the same facts touches the facts file. A type that the model does not find in a project of the model is not current.

| Data | Mark |
|---|---|
| Facts file | The write time of the facts file |
| Library | The hash and the time of its DLL or of its library file |
| Definition file | The source files of the definition project: the facts file with all its files in `<block>/Definition/`. A file that is newer than that facts file is not current. The definition file is not current if that facts file is newer. With no definition project: the definition file |
| Check config | The input files (`.umpireconfig`, the project and config files). The check makes these marks at each run, so they are always current |

A changed definition file is not current (`UMP030803`). Thus the compile of a changed definition has no architecture error and does not stop the job that writes the files. A count in the analyzer is a warning if the block has many projects, because a file that is not compiled is in no facts file.

## Analyzer

The analyzer entry of the engine sends the compile job, and the CheckTypes operation does the work:

1. At the start the engine finds `State/` from the nearest `.umpireconfig` and asks the entry for the declarations of its project (`ModelSource`). It loads the architecture with them.
2. For each type the entry gives the name, and the engine runs the three checks with the references of that type.
3. At the end the engine writes `State/Facts/<Assembly>.facts.json` of the project.

It writes only in a compiler process (`csc`, `VBCSCompiler`), and not with `DesignTimeBuild` or a compile error. `UmpireSaveFacts` selects another answer for one run. The compile does steps 1 and 2 only in an editor. In a build it only writes, with no definition, and the build job gives the findings. The analyzer writes a facts file only for a compilation that obeys the two rules below (`FactsScope`). Reason: a Unity project has many package assemblies, and their facts files are large.

- The compilation is an Umpire assembly (`Umpire` or `Umpire.*`), or it references one.
- No source folder of the compilation is in an ignored folder of the block: `umpire.check.ignored_folders` of the nearest `.umpireconfig`, and `Library/` and `Packages/`.

The `notCompiled` list of a facts file leaves out the files in the ignored folders.

An editor compile reads `State/` of the last build (`ModelRun.Load`):

| Case | Result |
|---|---|
| The project file is directly in the block folder, or the project has no project file (Unity) | The compile checks the types |
| The project file is in a folder below the block folder | No check: `State/` does not tell which projects belong to an inner block |
| `State/Definitions/` has no file for the selected architecture (for example the first build) | No check |
| A type with no source path, or a use of a type that no facts file has | Not placed, and the use is not checked (`IgnoresUnknown`): the compile reads no DLL |

The analyzer finds `.umpireconfig` with a search up from the source folders of the compile. It needs no MSBuild property, so it works in Unity too. The MSBuild values `TargetFrameworks` and `MSBuildProjectFullPath` are optional extras: the first gives the TFM suffix, the second gives `projectFile`.

The package build runs the compile job on the source of each shipped Umpire DLL (`UmpireLibraryPass` in `src/packages/Engine/Umpire.Engine.csproj`). With `UmpireLibrary`, the compile saves the library facts of the DLL, with the source paths under `/_/`. The package `Umpire.Engine` ships them in `tools/net8.0/libraries/`.

| Code | Meaning |
|---|---|
| `UMP030801` | The model cannot load, or the job failed |
| `UMP030802` | A facts file is missing or not valid |
| `UMP030803` | A facts file, a library, the definition or the block file is old |
| `UMP030804` | The facts file is not saved |
| `UMP030805` | The check is not complete |
| `UMP030806` | Two projects have the same assembly name, so the facts file is not saved (an error) |
| `UMP030807` | The compile saves no facts file by design: the compilation does not use Umpire, or all its source folders are in ignored folders (an info) |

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
- A facts file lists the source files of its project folder that the compile does not read. A new excluded file lowers findings until that project compiles. A folder with its own project and no facts file is not examined.
- A definition helper outside the definition folder has no mark.
- A reference that is not in the model, for example a package with no library file, has no mark.
- The caller selects the DLL path of a mark. A path in `bin` is absent after a clean, and then the findings of that build are warnings.

## Open questions

- What writes the library facts of a package (`Umpire.dll`) for a host with no engine, for example Unity?
- A facts file has about 7 KB for each type. Is a name table necessary?
- A missing facts file gives a warning only in a project that references the missing project. Must each project of the block give it?
- Does a `nameof`, a constant or an enum value of a denied type break a use rule?
