# Data model

The check reads the files in `State/` and the library facts, and makes one Architecture in memory from them. Each file has one writer, one version and a stable text. Two writes of the same data give the same bytes. This document gives each stage, each record with a real example, and the rules for a fact to add.

The checks that read this data are in [check-model.md](check-model.md). The open gaps are in [t3-findings.md](t3-findings.md).

## Stages

```mermaid
flowchart LR
    C["Definition (C#)"] -->|ExportModel writes| D["Definitions/*.definition.json"]
    S["Source code"] -->|analyzer writes| F["Facts/*.facts.json"]
    P["Umpire projects"] -->|jobs bundle writes| L["BundleFacts/<Bundle>.facts.json"]
    D -->|loads| A["Architecture (memory)"]
    F -->|loads| A
    L -->|loads| A
    A -->|gives| R["Model rules"]
    D -->|inputs| T["Stamps/*.stamp"]
    F -->|inputs| T
    L -->|inputs| T
    G["Configs, DLLs, engine"] -->|inputs| T
```

| Stage | File | Writer | Time of write | Readers |
|---|---|---|---|---|
| Definition | `Definition/*.cs` of the block | The developer | By hand | ExportModel (`DefinitionSource`) |
| Definition data | `State/Definitions/<FullTypeName>.definition.json` | ExportModel (`DefinitionFile.Write`) | Each `jobs build` | `StateModel.Load`, `StampScope` |
| Facts file | `State/Facts/<Assembly>.facts.json` | Analyzer entry (`FactsFile.Save`) | End of each compile | `StateModel.Load`, `StampScope` |
| Library facts | `<Assembly>.facts.json` next to each Umpire DLL; for a bundle, `src/packages/BundleFacts/<Bundle>.facts.json`, packed in `lib/<tfm>/` | Compile of an `Umpire.*` project (`UmpireLibrary`); for a bundle, `jobs bundle` (`BundleFactsFiles`) | Each build | `StateModel.Load` |
| Facts next to a DLL | `<bin>/<Assembly>.facts.json`, next to each Umpire DLL in source mode. MSBuild copies it with the DLL (`AllowedReferenceRelatedFileExtensions`), also to `umpire-definitions/` with a definition DLL | Analyzer of each `Umpire.*` project under `src/` (`UmpireLibrary`, `Directory.Build.targets`) | Each compile of the project | `StateModel.Load`: the build job through `StateInput.Bin`, the compile through the additional files of the references and of the definition DLL (`_UmpireReferenceFacts`, `Umpire.Facts.targets`) |
| Architecture | None (memory only) | `StateModel.Load` | Start of each check | Model rules, `CheckCompilation`, `Trust` |
| Stamp | `State/Stamps/<dotted path>.stamp` | Changes (`WriteBlockStamp`) | After a clean check | Changes (`FindBlockStamp`) |

A facts file name gets a `.<tfm>` suffix only for a project with two or more target frameworks. A library facts file has the shape of a facts file. A stamp name is the block path with `.` in place of `/`, for example `src.engine.stamp`. If the path is not plain, the name also gets `-<hash8>`. The stamp of the job root is `root.stamp`.

## Records

### Definition data

`DefinitionData` holds the definition as the code wrote it. These fields are type indexes into `types`:

- `name` and `kernel` of the definition.
- `concept`, `types`, `takenBy` and `namePattern.group` of a part.
- `concept` of a selection entry, a filter, a `count` verb and a `match` verb.
- `of` of a `countTypes` verb and of a `requiredType` or `notRequiredType` modifier.

The other fields, for example `version`, `modifiers`, `folderAliases` and `id`, are not type indexes. Example: `State/Definitions/Umpire.Kernels.ComponentDefinition.definition.json`.

The examples show one value on each line. The writer puts a tag object and each item below level 4 on one line. It writes no space after a colon.

```json
{
  "data": {
    "version": 5,
    "name": 4,
    "modifiers": [
      "allow"
    ],
    "types": [
      {
        "name": "System.Object",
        "assembly": "System.Private.CoreLib"
      },
      {
        "name": "Umpire.Architecture.Blocks.App",
        "assembly": "Umpire.Architecture"
      },
      {
        "name": "Umpire.Architecture.Blocks.Component",
        "assembly": "Umpire.Architecture"
      },
      {
        "name": "Umpire.Architecture.Blocks.Definition",
        "assembly": "Umpire.Architecture"
      },
      {
        "name": "Umpire.Kernels.ComponentDefinition",
        "assembly": "Umpire.Kernels.Definition"
      }
    ],
    "parts": [
      {
        "concept": 1,
        "id": "App",
        "tags": [
          "block"
        ]
      },
      {
        "concept": 2,
        "id": "App:Component",
        "tags": [
          "block"
        ],
        "types": [
          0
        ]
      },
      {
        "concept": 3,
        "id": "Definition",
        "tags": [
          "block"
        ],
        "folder": "Definition"
      }
    ]
  },
  "id": "Umpire.Kernels.ComponentDefinition"
}
```

| Field | Contains |
|---|---|
| `id` | The full type name of the definition. The file name is `<id>.definition.json` |
| `data` | The definition data: the fields below |
| `version` | 5 |
| `name` | Index of the definition type |
| `kernel` | Index of the `TKernel` of `Definition<TKernel>`. Absent with no kernel |
| `modifiers` | The options of the definition |
| `types` | `DataType`: `name`, `assembly`, `modifiers` of a concept `Configure` |
| `folderAliases` | `FolderAlias`: `folder`, `as` |
| `parts` | `DataPart` rows, in preorder |
| `rules` | `DataRule` rows, in code order: uses, counts, traits |

### Part

`DataPart` is one part of the part tree. Example from `UmpireEngine.EngineDefinition.definition.json`:

```json
{
  "concept": 45,
  "id": "App:{Feature}:{Slice}:Handlers.Requests",
  "types": [
    60
  ],
  "matches": [
    {
      "type": "match",
      "concept": 36,
      "filters": [
        {
          "type": "in",
          "concept": 49
        }
      ]
    }
  ]
}
```

| Field | Contains |
|---|---|
| `concept` | Index of the concept type |
| `id` | Concept names from the root, `:` between them, `{X}` for a group |
| `tags` | Part tags: `group`, `block`, `block-place`, `kernel-root` |
| `modifiers` | Options of `Define`, `requiredType`, `notRequiredType` |
| `types`, `takenBy` | Indexes of the `OfType` types and of the `TakenBy<T>` type |
| `matches` | `match` verbs of `Takes` and `TakenBy` |
| `namePattern` | `start`, `end`, `afterGroup`, `group` |
| `folder` | The resolved folder. Absent with no folder |
| `type`, `assembly` | `"external"` and the assembly of an `External` |

### Rule

`DataRule` has a `selection` and a `verb`. A selection has `entries` and `filters`. Example from `UmpireEngine.EngineDefinition.definition.json`:

```json
{
  "selection": {
    "entries": [
      {
        "concept": 7,
        "modifiers": [
          "self"
        ]
      }
    ]
  },
  "verb": {
    "type": "countTypes",
    "of": 23,
    "limits": [
      {
        "type": "exactly",
        "value": 1
      }
    ]
  }
}
```

### Tags

| Tag | Role interface | Words |
|---|---|---|
| Part tag | `IPartTag` | `group`, `block`, `block-place`, `kernel-root` |
| Modifier | `IModifier` | `allow`, `deny`, `open`, `closed`, `self`, `internal`, `other` and more |
| Part filter | `IPartFilter` | `under` (`concept`) |
| Pair filter | `IPairFilter` | `in` (`concept`, `modifiers`) |
| Limit | `ILimit` | `atLeast`, `atMost`, `exactly` (`value`) |
| Trait | `ITraitTag` | `static`, `sealed`, `immutable`, `anyOf`, `allOf`, `not` and more |
| Verb | `IVerb` | `use`, `count`, `countTypes`, `are`, `match` |

### Facts file

`FactsDocument` holds the types of one compile. Example: `State/Facts/Engine.Definition.facts.json`. The example shows one local entry, and its relations are shortened.

```json
{
  "version": 8,
  "projectFile": "Definition/Engine.Definition.csproj",
  "notCompiled": [],
  "filesWithNoType": [],
  "types": [
    {
      "ref": "UmpireEngine.ConfigLibraries, Engine.Definition",
      "local": true,
      "paths": [
        "Definition/ConfigLibraries.cs"
      ],
      "tags": [
        "kind:class",
        "visibility:public",
        "record"
      ],
      "relations": [
        {
          "kind": "Base",
          "target": "Umpire.Architecture.External, Umpire.Architecture",
          "args": []
        },
        {
          "kind": "Expose",
          "target": "System.String, System.Runtime",
          "args": [],
          "access": "Public",
          "member": "Assembly"
        }
      ]
    }
  ],
  "id": {
    "project": "Engine.Definition"
  }
}
```

| Field | Contains |
|---|---|
| `version` | 8 |
| `projectFile` | The project file. Absent for a compile with no MSBuild, for example Unity |
| `notCompiled` | Source files of the project folder that the compile does not read |
| `filesWithNoType` | Compiled files with no type, for example `AssemblyInfo.cs` |
| `types` | `FactsEntry` rows, sorted by name, then by assembly |
| `id` | `FactsId`: `project` (the assembly name) and `target` (only for a project with two or more target frameworks). The file name is `<project>.facts.json` or `<project>.<target>.facts.json` |

Each path in a facts file is relative to the job root: the folder of the root `.umpireconfig`. A file outside the job root gets a path with `../`, for example a shared build file; only a file on another drive keeps its full path. So a facts file has no path of the clone. The reader computes the other values of a compile:

| Value | Source on read |
|---|---|
| Project | `id.project` |
| Target | `id.target`, if the id has one |
| Project folder | The folder of `projectFile`. With no `projectFile`, the common folder of the written paths. A path outside the job root or in a shared build folder (a name that ends with `~`) does not count |
| Block | The nearest folder with a `.umpireconfig`, from the project folder up to the job root |

The agreed shape has only `version`, `types` and `id`. Two top fields stay:

- `projectFile`: the clean step deletes the facts of a removed project, and the analyzer finds two projects with one assembly name. The facts file name is the assembly name, and a project file can have another name, so the reader cannot find the project file from the facts file name.
- `notCompiled`: a reader that lists the files of the project folder cannot tell a file that the compile excluded from a file that is new after the compile. The check of old facts needs the list. A list of the compiled files has the same problem.

The clean step of the check deletes a facts file whose project file does not exist. With no `projectFile`, it deletes a facts file whose project folder does not exist. It also deletes a facts file whose path a newer facts file of another project has (an assembly that got a new name). The analyzer does not save the facts of a project if a facts file with the same assembly name has another project file that exists. With no `projectFile`, the test is: the saved facts have no path of this compile, and one of their source files still exists.

| Entry field | Contains |
|---|---|
| `ref` | The type name text `<full metadata name>, <assembly>` (`TypeRef`) |
| `local` | `true` for a type of this compile |
| `paths` | The written source files, relative to the job root |
| `tags` | The tag names of the `TypeTag` family (Umpire.Architecture): `kind:<kind>`, `visibility:<access>`, then `abstract`, `static`, `sealed`, `record`, `partial`, `read-only`, `ref-like`, then `mutable:members:'<name>'` with the fields and setters that can change |
| `relations` | `Relation` rows (Umpire.Architecture) |

| Relation field | Contains |
|---|---|
| `kind` | `Base`, `Implements`, `Expose`, `Attribute`, `MemberAttribute`, `Use` (`RelationKind`, in this order) |
| `target`, `args` | Type name texts, as `ref` |
| `access` | `Public` or `Internal`, only on `Expose` |
| `member` | The member name, only on `Expose` and `MemberAttribute`. A method has its parameter types, for example `Replay(App.Created)` |

### Stamp

`StampRecord` holds one SHA-256 value of all inputs of the check and its id: the folder path relative to the job root. Example: `State/Stamps/...framework.Kernel-505af7a5.stamp`.

```json
{
  "value": "DCEC9B734DDC1C880F6786040776F9327A56B6F2F53DB142F72EF9FCFC594017",
  "id": "../framework/Kernel"
}
```

The clean step (`StampFiles.Clean`) deletes each stamp whose folder does not exist, and each stamp file that is not a `StampRecord` (an old stamp with no `id`, or bad JSON). It keeps a stamp that it cannot read or delete.

| Input line | Source |
|---|---|
| `engine` | The entry module and the hash of each `Umpire*.dll` of the engine |
| `run` | The job, the references, the ignored folders, the project checks |
| `target` | The check entry of the block |
| `definition` | The hash of the definition data file |
| `facts` | `StampInput` (`name`, `hash`) of each facts file and each library file |
| `config` | `StampInput` of the root config, the nearest config of the block, the job configs and each config below the block |
| `bin` | `StampInput` of the definition DLLs, app DLLs, the `*.facts.json` files in the bin, Umpire versions, the definition folders of the block and its own definition folder |

`StampInputs.Value` sorts each list by name, joins the lines with LF and hashes the text. A facts file has no full path of the job root, so its hash is the same in each clone.

### Architecture

The Architecture is memory only. `StateModel.Load` makes it for one block at the start of each check.

```csharp
public sealed record Architecture(Inputs Inputs, IReadOnlyList<ArchType> Types, Map Map);
public sealed record Inputs(Sources Sources, CheckConfig Config, DefinitionData Definition, IReadOnlyList<LoadedFacts> Facts);
public sealed record ArchType(TypeRef Ref, IReadOnlyTagSet<TypeTag> Tags, IReadOnlyList<Relation> Relations);
public sealed record Instance(TypeRef Type, Part Part, string Path, IReadOnlyList<string> Files);
```

| Member | Contains |
|---|---|
| `Inputs` | The source files, the check config, the definition data, the facts files as read |
| `Types` | One `ArchType` for each type of the block that binds to a part |
| `Map.Of(type)` | The `Instance` of a type: its part, folder and files |
| `Map.FollowsUser(type)` | True for a helper that gets the part of its user |
| `Map.NeighborsOf(type)` | The types that share the folder of the type |
| `Map.Conflicts` | Each `SharedFolder`: a type that fits two parts in one folder |
| `Lineage` | The base chain of each type, from all facts files |

## Where to add a fact

| The fact is | Put it in | Form |
|---|---|---|
| A fact of one type (kind, access, trait) | Facts file | A tag on the type entry |
| A link between two types | Facts file | A relation |
| A fact of a part | Definition data | A part tag, a modifier or a `DataPart` field |
| A fact of a rule | Definition data | A modifier, a filter or a verb field |
| A value that the check derives | Architecture | A member, memory only |
| An input of the skip decision | Stamp | A line in `StampInputs` |

## Memory or file

- A file holds only data that another process reads. Example: the analyzer writes facts, the build job reads them.
- A value that the check can derive from the files stays in memory. Example: merged types, bindings, instances.
- Each file has one writer. Two writers of one file are forbidden.
- A file holds the source data, not the result of a rule. The definition data has no use pairs and no generated counts.

## Field or tag

| The fact is | Use | Example |
|---|---|---|
| Yes or no | A tag word | `"sealed"`, `"closed"` |
| A small fact with a role | A tag object with `type` | `{"type": "exactly", "value": 1}` |
| A structured value | A record field | `namePattern`, `paths` |

- Give each tag the base `ITag` and one role interface. The role sets where the tag can be.
- The definition data reads each tag with `RecordTagConverter`: a word, or an object with `type`. Give the record a static `Words` field.
- A facts file writes each tag of the `TypeTag` family as one string with `TagConverter` and `TagSetConverter`, for example `kind:class`. `TagTypes.Scan` finds the tag records.
- A tag with no data is a word. A tag with data is an object.

## Versions and stable write

| File | Version field | Current | Reader on another version |
|---|---|---|---|
| Definition data | `data.version` | 5 (`DefinitionData.CurrentVersion`) | Ignores the file. The next build writes it again |
| Facts file | `version` | 8 (`ProjectFacts.CurrentFormat`) | Refuses the file (`UMP030802`) |
| Library facts | `version` | 8 | Refuses the file |
| Stamp | None | `StampRecord` (`value`, `id`) | Ignores the stamp, and the clean step deletes it. The check runs on the block again |

If a change makes the shape different, increase the version. A reader reads only its own version. A reader also fails on an unknown field.

Each writer obeys these rules:

1. Write the fields in the order of the record.
2. Sort each list, or keep the order of the code (parts, rules).
3. Do not write a `null`.
4. Write LF line ends and no BOM.
5. Save with `JsonFileRepository`. It writes only if the text is different, under a lock, with a temporary file.
