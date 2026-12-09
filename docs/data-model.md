# Data model

The check reads the files in `State/` and the library facts, and makes one Architecture in memory from them. Each file has one writer, one version and a stable text. Two writes of the same data give the same bytes. This document gives each stage, each record with a real example, and the rules for a fact to add.

The checks that read this data are in [check-model.md](check-model.md). The open gaps are in [t3-findings.md](t3-findings.md).

## Stages

```mermaid
flowchart LR
    C["Definition (C#)"] -->|ExportModel writes| D["Definitions/*.definition.json"]
    S["Source code"] -->|analyzer writes| F["Facts/*.facts.json"]
    P["Umpire projects"] -->|jobs bundle writes, at pack| L["<Bundle>.facts.json in the package"]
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
| Library facts | `<Assembly>.facts.json` next to each Umpire DLL; for a bundle, `<Bundle>.facts.json` in the obj folder of the bundle at pack, packed in `lib/<tfm>/` | Compile of an `Umpire.*` project (`UmpireLibrary`); for a bundle, `jobs bundle` (`BundleFactsFiles`) | Each build; for a bundle, each pack | `StateModel.Load` |
| Facts next to a DLL | `<bin>/<Assembly>.facts.json`, next to each Umpire DLL in source mode. MSBuild copies it with the DLL (`AllowedReferenceRelatedFileExtensions`). The engine also reads it next to a definition DLL of `--definitions` | Analyzer of each `Umpire.*` project under `src/` (`UmpireLibrary`, `Directory.Build.targets`) | Each compile of the project | `StateModel.Load`: the build job through `StateInput.Bin`, the compile through the additional files of the references and of the definition DLL (`_UmpireReferenceFacts`, `Umpire.Facts.targets`) |
| Architecture | None (memory only) | `StateModel.Load` | Start of each check | Model rules, `CheckCompilation`, `Trust` |
| Stamp | `State/Stamps/<dotted path>.stamp` | Changes (`WriteBlockStamp`) | After a clean check | Changes (`FindBlockStamp`) |

A facts file name gets a `.<tfm>` suffix only for a project with two or more target frameworks. A library facts file has the shape of a facts file. A stamp name is the block path with `.` in place of `/`, for example `src.engine.stamp`. If the path is not plain, the name also gets `-<hash8>`. The stamp of the job root is `root.stamp`.

## Records

### Definition data

`DefinitionData` holds the definition as the code wrote it. In memory, these fields are type indexes into `types`:

- `name` and `kernel` of the definition.
- `concept`, `types`, `takenBy` and `namePattern.group` of a part.
- `concept` of a selection entry, a filter, a `count` verb and a `match` verb.
- `of` of a `countTypes` verb and of a `required-type` or `not-required-type` tag.

The file gives each of these types by its short name (`DataNames`), except the `of` of a tag: a tag keeps the index. The short name is the shortest end of the full name that no other type of the file has, with `.` for `+`. If no end is unique, the name is `<full name>@<assembly>`. A short name is never the name of a tag. The reader makes the same names from `types`, and maps each name back to its index.

The writer (`DefinitionFiles.Lines`) puts each key on its own line. A list of values that fits in 100 characters stays on one line. The writer leaves out an empty list, an empty tag set and a `false` `afterGroup` (`DefinitionForm`). Example: `State/Definitions/Umpire.Kernels.ComponentDefinition.definition.json`. The examples are copies of the files.

```json
{
  "data": {
    "version": 10,
    "name": "ComponentDefinition",
    "tags": ["permission:allow"],
    "types": [
      "System.Object@System.Private.CoreLib",
      "Umpire.Architecture.Blocks.App@Umpire.Architecture",
      "Umpire.Architecture.Blocks.Component@Umpire.Architecture",
      "Umpire.Architecture.Blocks.Definition@Umpire.Architecture",
      "Umpire.Kernels.ComponentDefinition@Umpire.Kernels.Definition"
    ],
    "parts": [
      {
        "concept": "App",
        "id": "App",
        "tags": ["block"]
      },
      {
        "concept": "Component",
        "id": "App:Component",
        "tags": ["block"],
        "types": ["Object"]
      },
      {
        "concept": "Definition",
        "id": "Definition",
        "tags": ["block"],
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
| `version` | 10 |
| `name` | The short name of the definition type |
| `kernel` | The short name of the `TKernel` of `Definition<TKernel>`. Absent with no kernel |
| `tags` | The option tags of the definition, for example `permission:allow`. Absent if empty |
| `types` | `DataType` texts: `<full metadata name>@<assembly>`, then the option tags of a concept `Configure`, with a space between them. A type text has no space and no quote |
| `folderAliases` | `FolderAlias`: `folder`, `as`. Absent if empty |
| `parts` | `DataPart` rows, in preorder |
| `rules` | `DataRule` rows, in code order: uses, counts, traits. Absent if empty |

### Part

`DataPart` is one part of the part tree. Example from `UmpireEngine.EngineDefinition.definition.json`:

```json
{
  "concept": "Handlers.Requests",
  "id": "App:{Feature}:{Slice}:Handlers.Requests",
  "types": ["RequestHandler`2"],
  "matches": ["match Contracts.Requests in:Slice"]
}
```

| Field | Contains |
|---|---|
| `concept` | The short name of the concept type |
| `id` | Concept names from the root, `:` between them, `{X}` for a group |
| `tags` | Data tags (`group`, `block`, `block-place`, `kernel-root`, `required-type`, `not-required-type`) and the option tags of `Define`. Absent if empty |
| `types`, `takenBy` | The short names of the `OfType` types and of the `TakenBy<T>` type |
| `matches` | The verb texts of the `match` verbs of `Takes` and `TakenBy` |
| `namePattern` | `start`, `end`, `afterGroup` (absent if `false`), `group` (a short name) |
| `folder` | The resolved folder. Absent with no folder |
| `type`, `assembly` | `"external"` and the assembly of an `External` |

### Rule

`DataRule` is two texts, `selection` and `verb` (`RuleText`), and a `trait` for the verb `are`. Examples from `UmpireEngine.EngineDefinition.definition.json`:

```json
{
  "selection": "Pack",
  "verb": "countTypes Architecture.Definition atLeast:1"
},
{
  "selection": "Contracts.Requests under:Feature",
  "verb": "are",
  "trait": {
    "anyOf": [
      "record",
      {
        "allOf": ["abstract", "kind:class"]
      }
    ]
  }
}
```

A text is words with a space between them. Each word is one of these:

| Word | Form | Example |
|---|---|---|
| Entry | A short name | `Domain` |
| Filter | `under:<name>` or `in:<name>` | `in:Slice` |
| Limit | `atLeast:<n>`, `atMost:<n>` or `exactly:<n>` | `exactly:1` |
| Tag | A tag name (see "Tags") | `depth:self` |

A tag goes to the word before it: an entry, an `in` filter, or the verb word. The shared filters of a selection come after all its entries. The own filters of one entry come right after it, in parentheses, for example `Ui (under:Feature) Data`.

| Verb | Text |
|---|---|
| `use` | `use <verb tags> <selection>`, for example `use permission:deny Domain depth:self in:Definition.Plugin other` |
| `count` | `count <verb tags> <name> <limits>`, for example `count depth:self Handlers.Commands exactly:1` |
| `countTypes` | `countTypes <verb tags> <name> <limits>` |
| `match` | `match <verb tags> <name> <filters>` |
| `are` | `are`. The trait is in `trait` |

### Tags

A tag in a definition file is the name of a tag record (see [tags.md](tags.md)).

| Kind | Code | Names in the file |
|---|---|---|
| Option tag | `PartOption` records (Umpire.Architecture): `Permission`, `Access`, `Depth`, `Boundary`, `SameConcept`, `Presence` | `permission:deny`, `access:internal`, `depth:self`, `boundary:open`, `same-concept:uses` |
| Data tag | `DataTag` records | `group`, `block`, `block-place`, `kernel-root`, `other`, `reverse`, `one-kind`, `required-type:of:<n>` |
| Filter | `IFilter` (an `IDataNode`) | `under`, `in` |
| Limit | `ILimit` (an `IDataNode`) | `atLeast`, `atMost`, `exactly` |
| Verb | `IVerb` (an `IDataNode`) | `use`, `count`, `countTypes`, `are`, `match` |
| Trait | `Trait` of an `are` verb | A `TypeTag` name (`static`, `kind:struct`), or `anyOf`, `allOf`, `not` |

### Facts file

`FactsDocument` holds the types of one compile. Example: `State/Facts/Engine.Definition.facts.json`. The example shows one local entry, and its relations are shortened.

The writer (`FactsText.Lines`) puts each key on its own line. A list of values that fits in 100 characters stays on one line. Each relation is one text on its own line. The writer leaves out an empty list and a `local` value that it can compute (`FactsForm`).

```json
{
  "version": 11,
  "id": {"project": "Engine.Definition"},
  "projectFile": "Definition/Engine.Definition.csproj",
  "references": ["System.Runtime"],
  "types": [
    {
      "ref": "UmpireEngine.ConfigLibraries",
      "paths": ["Definition/ConfigLibraries.cs"],
      "tags": ["kind:class", "visibility:public", "record"],
      "relations": [
        "base Umpire.Architecture.External@Umpire.Architecture",
        "expose:public:'Assembly' System.String@System.Runtime"
      ]
    }
  ]
}
```

| Field | Contains |
|---|---|
| `version` | 11 |
| `id` | `FactsId`: `project` (the assembly name) and `target` (only for a project with two or more target frameworks). The file name is `<project>.facts.json` or `<project>.<target>.facts.json` |
| `projectFile` | The project file. Absent for a compile with no MSBuild, for example Unity |
| `notCompiled` | Source files of the project folder that the compile does not read. Absent if empty |
| `filesWithNoType` | Compiled files with no type, for example `AssemblyInfo.cs`. Absent if empty |
| `references` | The assemblies of the outside types with no relation, sorted. An assembly that an outside entry of `types` has is not in the list. Absent if empty |
| `types` | `FactsEntry` rows, sorted by name, then by assembly. An outside type with no relation, no path and no tag has no entry: its assembly is in `references` |

Each path in a facts file is relative to the job root: the folder of the root `.umpireconfig`. A file outside the job root gets a path with `../`, for example a shared build file; only a file on another drive keeps its full path. So a facts file has no path of the clone. The reader computes the other values of a compile:

| Value | Source on read |
|---|---|
| Project | `id.project` |
| Referenced assemblies | The assemblies of the outside entries of `types`, and `references` |
| Target | `id.target`, if the id has one |
| Project folder | The folder of `projectFile`. With no `projectFile`, the common folder of the written paths. A path outside the job root or in a shared build folder (a name that ends with `~`) does not count |
| Block | The nearest folder with a `.umpireconfig`, from the project folder up to the job root |

The agreed shape has only `version`, `types` and `id`. Two top fields stay:

- `projectFile`: the clean step deletes the facts of a removed project, and the analyzer finds two projects with one assembly name. The facts file name is the assembly name, and a project file can have another name, so the reader cannot find the project file from the facts file name.
- `notCompiled`: a reader that lists the files of the project folder cannot tell a file that the compile excluded from a file that is new after the compile. The check of old facts needs the list. A list of the compiled files has the same problem.

The clean step of the check deletes a facts file whose project file does not exist. With no `projectFile`, it deletes a facts file whose project folder does not exist. It also deletes a facts file whose path a newer facts file of another project has (an assembly that got a new name). The analyzer does not save the facts of a project if a facts file with the same assembly name has another project file that exists. With no `projectFile`, the test is: the saved facts have no path of this compile, and one of their source files still exists.

| Entry field | Contains |
|---|---|
| `ref` | The type name text `<full metadata name>@<assembly>`. A type of the own assembly (`id.project`) has no `@<assembly>` |
| `local` | `true` for a type of this compile. Absent if it is the default: `true` for a type of the own assembly, else `false` |
| `paths` | The written source files, relative to the job root. Absent if empty |
| `tags` | The names of the `TypeTag` records (Umpire.Architecture): `kind:<kind>`, `visibility:<visibility>`, then `abstract`, `static`, `sealed`, `record`, `partial`, `read-only`, `ref-like`, then `mutable:members:'<name>'` with the fields and setters that can change. Absent if empty |
| `relations` | The relation texts (`RelationText`), one on each line. Absent if empty |

A relation text is `<head> <target>`. The head has the grammar of a tag (`TagText`): parts with `:`, and a member in quotes with the escapes `\'` and `\\`.

| Part | Contains |
|---|---|
| Kind | `base`, `implements`, `expose`, `attribute`, `memberAttribute`, `use` (`RelationKind`, in this order) |
| Access | `public` or `internal`, only on `expose` |
| Member | The member name in quotes, only on `expose` and `memberAttribute`. A method has its parameter types with no namespace, for example `'Replay(Created)'`. An explicit interface member keeps the interface name, for example `` 'IPartChain.OfType(Nullable`1<Boolean>)' `` (`MemberText`) |
| Target | A type name text, as `ref`. Type arguments follow in `<...>`, separated by `,`, for example ``implements Kit.IHandler`1@Kit<Notes.Note>`` |

An `expose` relation with no type arguments puts all targets of one member on one line, separated by a space, for example `expose:public:'Of(String)' System.Boolean@netstandard System.String@netstandard`. The reader gives one `Relation` for each target, sorted as the writer sorts them.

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
| `facts` | `StampInput` (`name`, `hash`) of each facts file that the check binds (`StateModel.UsedBy`: the facts of the block and of the projects that they reference, also through other references), and of each facts file that cannot be read |
| `config` | `StampInput` of the root config, the nearest config of the block, the job configs and each config below the block |
| `bin` | `StampInput` of the definition DLLs, app DLLs, the `*.facts.json` files in the bin, Umpire versions, the definition folders of the block and its own definition folder |

`StampInputs.Value` sorts each list by name, joins the lines with LF and hashes the text. A facts file has no full path of the job root, so its hash is the same in each clone. A DLL hash (`DllContent.Hash`) sets the build ids to zero first: the PE time stamp, the MVID, and the time stamp and the data of each debug entry (for example the PDB id and the PDB checksum). These ids come from the PDB, and the PDB of a Razor app has absolute paths, so the full file is different in each clone. The facts of an unrelated block are not an input, because a test project can build after the check of another block. The check loads the same facts (`StateModel.Load` takes only the facts of `StateModel.UsedBy`), so an unrelated facts file cannot change a finding. A test project of a block runs the check of the root project again after its own build, but only after a compile of the test project or of one of its project references (not the root project).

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
| A fact of a part | Definition data | A data tag, an option tag or a `DataPart` field |
| A fact of a rule | Definition data | An option tag, a filter or a verb field |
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
| Yes or no | A tag record with no data | `"sealed"`, `"block"` |
| One value of a closed list | A static value of a tag record | `"depth:self"`, `"kind:class"` |
| A small fact with a role | A data node with `type` | `{"type": "exactly", "value": 1}` |
| A structured value | A record field | `namePattern`, `paths` |

- A tag is a record on `Tag`. `TagTypes.Scan` finds the tag records and gives each one its name. `TagConverter` and `TagSetConverter` write each tag as one string.
- A data node implements `IDataNode` and has a static `Words` field. `DataNodeConverter` reads a word or an object with `type`.
- `TraitConverter` writes the trait of an `are` verb. `JsonFiles` holds all converters.

## Versions and stable write

| File | Version field | Current | Reader on another version |
|---|---|---|---|
| Definition data | `data.version` | 10 (`DefinitionData.CurrentVersion`) | Ignores the file and gives the warning `UMP030810`. The next build of its block writes it again |
| Facts file | `version` | 11 (`ProjectFacts.CurrentFormat`) | Refuses the file (`UMP030802`) |
| Library facts | `version` | 11 | Refuses the file |
| Stamp | None | `StampRecord` (`value`, `id`) | Ignores the stamp, and the clean step deletes it. The check runs on the block again |

If a change makes the shape different, increase the version. A reader reads only its own version. A reader also fails on an unknown field.

Each writer obeys these rules:

1. Write the fields in the order of the record.
2. Sort each list, or keep the order of the code (parts, rules).
3. Do not write a `null`.
4. Write LF line ends and no BOM.
5. Save with `JsonFileRepository`. It writes only if the text is different, under a lock, with a temporary file.
