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
| Architecture | None (memory only) | `StateModel.Load` | Start of each check | Model rules, `CheckTypes`, `Trust` |
| Stamp | `State/Stamps/<dotted path>.stamp` | Changes (`WriteBlockStamp`) | After a clean check | Changes (`FindBlockStamp`) |

A facts file name gets a `.<tfm>` suffix only for a project with two or more target frameworks. A library facts file has the shape of a facts file. A stamp name is the block path with `.` in place of `/`, for example `src.engine.stamp`. If the path is not plain, the name also gets `-<hash8>`. The stamp of the job root is `root.stamp`.

## Records

### Definition data

`DefinitionData` holds the definition as the code wrote it. These fields are type indexes into `types`:

- `name` and `kernel` of the definition.
- `concept`, `types`, `takenBy` and `namePattern.group` of a part.
- `type` of a selection entry.
- `concept` of a filter, a `count` verb and a `match` verb.
- `of` of a `countTypes` verb and of a `requiredType` or `notRequiredType` modifier.

The other fields, for example `version`, `modifiers`, `folderAliases` and `id`, are not type indexes. Example: `State/Definitions/Umpire.Kernels.ComponentDefinition.definition.json`.

The examples show one value on each line. The writer puts a tag object and each item below level 4 on one line. It writes no space after a colon.

```json
{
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
}
```

| Field | Contains |
|---|---|
| `version` | 5 |
| `name` | Index of the definition type |
| `kernel` | Index of the `TKernel` of `Definition<TKernel>`. Absent with no kernel |
| `modifiers` | The options of the definition |
| `types` | `DataType`: `name`, `assembly`, `modifiers` of a concept `Configure` |
| `folderAliases` | `FolderAlias`: `folder`, `as` |
| `parts` | `DataPart` rows, in preorder |
| `rules` | `DataRule` rows, in the order of the code: one row for each statement of the rule book |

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
        "type": 7,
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

A type place rule (`Type<T>().OnlyIn<S>()`) is a row with the verb `onlyIn`. Its selection has one entry: the kept type. The `selection` of the verb holds the places, with the scope filter of a concept rule. The writer puts the verb on one line:

```json
"verb":{"type":"onlyIn","selection":{"entries":[{"type":7},{"type":12}],"filters":[{"type":"under","concept":5}]}}
```

The `modifiers` of a selection entry hold each tag of the rule call, in the order `open`/`closed`, `self`/`withChildren`, `internal`/`public`. Two values of one key both stay, for example `["internal","public"]` from `Access.Internal & Access.Public`. A reader takes the last value of each key.

### Tags

| Tag | Role interface | Words |
|---|---|---|
| Part tag | `IPartTag` | `group`, `block`, `block-place`, `kernel-root` |
| Modifier | `IModifier` | `allow`, `deny`, `open`, `closed`, `self`, `withChildren`, `internal`, `other`, `not` and more. On a part row, `withChildren` gives the own modifiers of the part to the parts below it |
| Part filter | `IPartFilter` | `under` (`concept`, `modifiers`). The modifier `not` makes it an `Outside<T>()` filter: `{"type":"under","concept":6,"modifiers":["not"]}` |
| Pair filter | `IPairFilter` | `in` (`concept`, `modifiers`) |
| Limit | `ILimit` | `atLeast`, `atMost`, `exactly` (`value`) |
| Trait | `ITraitTag` | `static`, `sealed`, `immutable`, `anyOf`, `allOf`, `not` and more. `anyOf` and `allOf` have all their items in one list `of` |
| Verb | `IVerb` | `use`, `count`, `countTypes`, `are`, `onlyIn` (`selection`), `match` |
| Type tag (facts) | `ITypeTag` | `class`, `public`, `abstract`, `record` and more (`TypeTag`); `mutable` (`members`, `MutableTag`) |

### Facts file

`FactsDocument` holds the types of one compile. Example: `State/Facts/Engine.Definition.facts.json`. The example shows one local entry, and the relations are shortened. Thus some `target` values point to entries that the example does not show.

```json
{
  "version": 7,
  "projectFile": "Definition/Engine.Definition.csproj",
  "types": [
    {
      "local": true,
      "name": "UmpireEngine.ConfigLibraries",
      "assembly": "Engine.Definition",
      "paths": [
        "Definition/ConfigLibraries.cs"
      ],
      "tags": [
        "class",
        "public",
        "record",
        {
          "type": "mutable",
          "members": [
            "Names"
          ]
        }
      ],
      "relations": [
        {
          "type": "base",
          "target": 11
        },
        {
          "type": "implements",
          "target": 0,
          "args": [
            11
          ]
        },
        {
          "type": "expose",
          "target": 2,
          "access": "public",
          "member": "Names"
        },
        {
          "type": "use",
          "target": 7
        }
      ]
    }
  ]
}
```

| Field | Contains |
|---|---|
| `version` | 7 |
| `projectFile` | The project file. Absent for a compile with no MSBuild, for example Unity |
| `notCompiled` | Source files of the project folder that the compile does not read |
| `filesWithNoType` | Compiled files with no type, for example `AssemblyInfo.cs` |
| `types` | `FactsEntry` rows, sorted by name, then by assembly |

Each path in a facts file is relative to the job root: the folder of the root `.umpireconfig`. A file outside the job root gets a path with `../`, for example a shared build file; only a file on another drive keeps its full path. So a facts file has no path of the clone. The reader computes the other values of a compile:

| Value | Source on read |
|---|---|
| Project | The file name, `<Project>.facts.json` or `<Project>.<tfm>.facts.json` |
| Target | The `<tfm>` suffix of the file name, if it has one |
| Project folder | The folder of `projectFile`. With no `projectFile`, the common folder of the written paths. A path outside the job root or in a shared build folder (a name that ends with `~`) does not count |
| Block | The nearest folder with a `.umpireconfig`, from the project folder up to the job root |

The agreed shape has only `version` and `types`. Two top fields stay:

- `projectFile`: the clean step deletes the facts of a removed project, and the analyzer finds two projects with one assembly name. The facts file name is the assembly name, and a project file can have another name, so the reader cannot find the project file from the facts file name.
- `notCompiled`: a reader that lists the files of the project folder cannot tell a file that the compile excluded from a file that is new after the compile. The check of old facts needs the list. A list of the compiled files has the same problem.

The clean step of the check deletes a facts file whose project file does not exist. With no `projectFile`, it deletes a facts file whose project folder does not exist. It also deletes a facts file whose path a newer facts file of another project has (an assembly that got a new name). The analyzer does not save the facts of a project if a facts file with the same assembly name has another project file that exists. With no `projectFile`, the test is: the saved facts have no path of this compile, and one of their source files still exists.

| Entry field | Contains |
|---|---|
| `local` | `true` for a type of this compile. Absent for an outside type |
| `name`, `assembly` | The full metadata name and the assembly |
| `paths` | The written source files, relative to the job root |
| `tags` | Kind, access, then `abstract`, `static`, `sealed`, `record`, `partial`, `readonly`, `ref` (words, `TypeTag`), then `{"type":"mutable","members":[...]}` (`MutableTag`) with the fields and setters that can change, in the order of the code |
| `relations` | `FactsRelation` rows |

| Relation field | Contains |
|---|---|
| `type` | `base`, `implements`, `expose`, `attribute`, `member-attribute`, `use` (in this order) |
| `target`, `args` | Indexes into `types` |
| `access` | `public` or `internal`, only on `expose` |
| `member` | The member name, only on `expose` and `member-attribute`. A method has its parameter types, for example `Replay(App.Created)` |

### Stamp

`StampRecord` holds the folder path and one SHA-256 value of all inputs of the check. Example: `State/Stamps/...framework.Kernel-505af7a5.stamp`.

```json
{
  "path": "../framework/Kernel",
  "value": "DCEC9B734DDC1C880F6786040776F9327A56B6F2F53DB142F72EF9FCFC594017"
}
```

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
public sealed record Inputs(Sources Sources, CheckConfig Config, DefinitionData Definition, IReadOnlyList<LoadedFacts> Facts);
public sealed record MergedType(TypeName Name, TypeName? Base, IReadOnlyList<TypeName> Bases, MergedData Data, string Source);
public sealed record TypeBinding(Part Part, TypeName Type, IReadOnlyList<string> Paths);
```

| Member | Contains |
|---|---|
| `Inputs` | The source files, the check config, the definition data, the facts files as read |
| `MergedTypes` | One `MergedType` for each full name and assembly, from all facts files and the types of the definition data |
| `Definition` | The resolved definition: counts added. A rule of a base concept applies to the parts of its derived concepts (see F17) |
| `Map.Bindings` | One `TypeBinding` for each type in the block |
| `Map.Instances`, `Map.GroupInstances` | Computed from the bindings |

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
- One converter (`TagJson`) reads each tag: a word, or an object with `type`. Add the record and its `Words` to `TagJson.Forms`.
- A tag with no data is a word. A tag with data is an object.

## Versions and stable write

| File | Version field | Current | Reader on another version |
|---|---|---|---|
| Definition data | `version` | 5 (`DefinitionData.CurrentVersion`) | Refuses the file. The next build writes it again |
| Facts file | `version` | 7 (`ProjectFacts.CurrentFormat`) | Refuses the file (`UMP030802`) |
| Library facts | `version` | 7 | Refuses the file |
| Stamp | None | `StampRecord` (`path`, `value`) | Ignores the stamp. The check runs on the block again |

If a change makes the shape different, increase the version. A reader reads only its own version. A reader also fails on an unknown field.

Each writer obeys these rules:

1. Write the fields in the order of the record.
2. Sort each list, or keep the order of the code (parts, rules).
3. Do not write a `null`, a `false` or an empty list.
4. Write LF line ends and no BOM.
5. Save with `StateFile.Save`. It writes only if the text is different, under a lock, with a temporary file.
