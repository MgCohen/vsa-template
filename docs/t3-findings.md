# T3 findings

The T3 build changes the shape of the Umpire state files. This list gives each break that the build caused or exposed, how the build disabled it, and what a fix needs. Later sessions fix the breaks from this list.

The design source is the page "State File Shapes" (Agreed tab and Final review list).

## Open items

The items below still need a fix. The full text of each item is in its section.

| Area | Items |
|---|---|
| Facts | 4 |
| Definition data | 7 |
| Architecture | 3 |
| Stamps | 4 |
| Rules and API | 5 |
| Docs and tests | 4 |

### Facts

- F2: keep all interfaces in `implements` until the facts have type parameters (see F2).
- F3: decide the position of a use finding.
- F4: give a file to each relation, or search the file of each use finding.
- F11: add a kind on `use` only if a rule needs it.

### Definition data

- F12: design the type place rules, then restore the export.
- F15: decide one meaning for `Takes` and `TakenBy`.
- F23: keep the match on the part, or give a selection a part path.
- F24: use one statement list in the rule book, if the code order is necessary.
- F25: decide if a definition from a package needs a mark.
- F30: forbid instance state in `Configure`, or write the options of each part.
- F31: decide if the file keeps the scope as a filter or as a field.

### Architecture

- F42: measure the load time on a large `State/` folder.
- F68: decide if a used block outside the `State/` scope needs facts, or a finding.
- F72: hash the facts of the definition project in the definition file, so that the compile sees each change of the definition.

### Stamps

- F9: decide if the check needs a hash of each source file.
- F33: use a mark with the write time only, if the hash time is too long.
- F52: hash only the facts files that the load of a block reads.
- F66: skip the ignored folders of the block in the inner config walk.

### Rules and API

- F14: decide which parts can use the settings of a module.
- F18: add a `TakenBy` part for the taken types of `HasTypes<object>`, if a definition needs it.
- F19: use only the base class arguments for the filter, refuse an `InSame` with no match, and report a filter on a part with its own folder.
- F20: add the level `.umpireconfig` to the option ladder.
- F62: rename the packages and assemblies with the package files work.

### Docs and tests

- F60: delete the old state folders by hand in each consumer.
- F67: vsa-unity follows the migration list (hand-over).
- F69: give the fixtures facts files, then remove the PDB source helper of the tests.
- F70: find why two CLI build tests sometimes fail in less than 60 ms.

## Overview

| ID | Area | PR | State |
|---|---|---|---|
| F1 | Facts top fields for T1 | 1 | Fixed: version 6 |
| F2 | Base chains in one facts file | 1 | Design change |
| F3 | Lines of findings | 1 | Text search; the ignored tests are deleted (cleanup PR 1.5) |
| F4 | Files of uses | 1 | Binding has all files, 1 test ignored |
| F5 | Member names | 1 | Fixed: version 7; the ignored tests are deleted (cleanup PR 1.5) |
| F6 | Generated files | 1 | Test changed |
| F7 | Freshness of library facts | 1 | Fixed in CR35: facts next to the DLL |
| F8 | Architecture selection by kernel | 1 | Fixed: chain from all State facts |
| F9 | Old facts and surfaces | 1 | Tests removed |
| F10 | Findings that old data hid | 1 | Fixed: rule restored |
| F11 | Kinds of uses | 1 | All read as Type |
| F12 | Type place rules | 2 | Export writes none, 12 tests ignored |
| F13 | Text of a match finding | 2 | Text changed, 1 test changed |
| F14 | Settings part of a module | 2 | Rule added, baseline changed |
| F15 | Two kinds of TakenBy | 2 | Kept, not decided in PR 4 |
| F16 | Old definition files in State | 2 | Fixed by F26 |
| F17 | Rules of a base concept | 2 | Decided: text as written |
| F18 | Counts of `HasTypes<object>` | 2 | Taken types are counted |
| F19 | Gaps of TakenBy and InSame | 2 | Recorded, not fixed in PR 4 |
| F20 | Option level `.umpireconfig` | 3 | Not read |
| F21 | Concepts with no facts | 3 | Fixed: facts next to the DLL, no bridge |
| F22 | Compile check with no concept facts | 3 | Fixed by F21 |
| F23 | Matches on the part rows | 3 | Design change |
| F24 | Order of the rules | 3 | Uses, counts, traits |
| F25 | Definition sources | 3 | Facts of the definition project; the ignored test is deleted (cleanup PR 1.5) |
| F26 | Old definition files | 3 | Not read |
| F27 | Resolved definition in tests | 3 | Tests write version 3, fixed in 4 |
| F28 | Gaps of the parity oracle | 3 | Closed: oracle removed |
| F29 | Group key of a match | 3 | Fixed: full types in both |
| F30 | Concept options from the first part | 3 | Recorded |
| F31 | Scope filters in the file | 3 | Recorded |
| F32 | Missing nullable fields | 3 | Decided: no null in a file |
| F33 | Hashes of the definition files | 3 | Hash not used |
| F34 | T1 hand-over done: block.json, BlockSettings and the old layout removed | 4 | Done, tests moved to State/ |
| F35 | Two base types of one type in the facts | 4 | Local entry wins, old-facts finding |
| F36 | Partial type in two instances | 4 | Finding `UMP020207` |
| F37 | Dead code after the Architecture | 4 | Removed, tests changed |
| F38 | Concept chains from the merged facts | 4 | Fixed: no bridge |
| F39 | Parity runs on the State/ layout | 4 | Fixed: new parity test |
| F40 | Edge cases of `UMP020207` | 4 | Fixed |
| F41 | Order of the full-name lookup in `MergedChains` | 4 | Fixed: order by assembly |
| F42 | Full load before the NoFacts step in the analyzer | 4 | Recorded |
| F43 | No test of the shipped `libraries/` step | 4 | Gone in CR35: no `libraries/` |
| F44 | Run stamp and `UMP030201` | 5 | Removed, tests changed |
| F45 | One stamp for each checked folder | 5 | Done, tests replaced |
| F46 | Stamp inputs | 5 | Each input that the check reads |
| F47 | Target of the stamp | 5 | Decided: check entry of the block |
| F48 | Definition file of the stamp | 5 | Definition DLLs hashed, only the file read again |
| F49 | Stamp names and the job root | 5 | Job root, names with no collision |
| F50 | Stamp reads in the Model module | 5 | Two Model commands |
| F52 | Cost of the stamp inputs | 5 | More checks again, by design |
| F53 | Source files with no compile | 5 | Accepted |
| F60 | Old state folders | 6 | Not read |
| F61 | New inner block and the outer stamp | 6 | Fixed: inner configs hashed |
| F62 | Names that stay for the package work | 6 | Kept |
| F63 | Name clashes of the renames | 6 | Aliases and other names |
| F64 | Field `id` of a part row | 6 | Decided: version 4 |
| F65 | Switch `UmpireSaveFacts` for a consumer | 6 | Fixed, build test |
| F66 | Cost of the inner config walk | 6 | Recorded, cost only |
| F67 | Hand-over to vsa-unity: old state names | 6 | Hand-over |
| F68 | Used blocks with no facts | B2-1 | Not found, not checked |
| F69 | PDB sources in the tests | B2-1 | Test helper |
| F70 | Flaky CLI build tests | B2-3 | Passed on a rerun |
| F71 | Consumer DLLs with structure | B2-4 | By design (CR35): no facts, one block |
| F72 | Old definition file in the compile | B1 | Write times, gaps recorded |

## F1: facts top fields for T1

- **Break:** the v5 facts file keeps the top fields `project`, `root`, `block`, `projectFile`, `target` and `notCompiled`, and adds `filesWithNoType`. The design has only `version` and `types`.
- **Cause:** T1 code reads them: `StateFacts` (regex on `block` and `root`), `StateFiles`, `FactsTarget`, `SourceFiles.HasNew`.
- **Disabled:** none. The fields stay as they were.
- **`filesWithNoType`:** the compiled source files with no type, for example `global using` files and `AssemblyInfo.cs`. Without them, `SourceFiles.HasNew` finds a "new" file at each run, and the check marks all facts as old.
- **Fixed:** version 6 has the top fields `projectFile` (optional), `notCompiled` and `filesWithNoType`, and all paths are relative to the job root. The reader computes the project and the target from the file name, the project folder from `projectFile` (else from the common folder of the paths), and the block from the nearest `.umpireconfig`. The reasons for `projectFile` and `notCompiled` are in `docs/data-model.md`.
- **Fix needs:** none.

## F2: base chains in one facts file

- **Break:** two relations differ from the agreed shape.
  - `implements` lists all interfaces of a type, also the inherited interfaces.
  - The `args` of the `base` relation also hold the type arguments of the deeper base types.
- **Cause:** the engine reads the full base chain and all interfaces of a type (`Lineage`, from the `base` and `implements` relations of the rows). An outside entry has no interface list. So one facts file must give the full chain.
- **Disabled:** none. An outside entry in the base chain of a local type gets a `base` relation to the next type of that chain.
- **Effects on the rules after a read:**
  - A nested type argument is not in `args`. For `Api : Base<List<InternalDto>>`, the exposure check does not see `InternalDto` (false negative).
  - The type arguments of a deeper base go to the direct `base` relation. For `A : B` and `B : Deep<Hidden>`, the exposure check gives A a "base type" exposure of `Hidden` (false positive).
  - The position of an argument in the `args` of a relation can differ from the old position.
- **Open:** a closed interface of a base type needs the type parameters of the base and the positions of the type arguments. For example, `SampleApp : App<SampleKernel>` gets `IAppEntry<SampleKernel>` from `App<TKernel> : IAppEntry<TKernel>`, and the kernel search (`AppKernels`, F8) reads that closed form. The facts have no type parameters, so the merged types cannot make it from direct interfaces. `implements` keeps all interfaces until the facts have the type parameters of a generic type and the position of each type argument of a relation (a design item).
- **Fix needs:** type parameters in the facts, then only the direct interfaces in `implements`.

## F3: lines of findings

- **Break:** the facts have no line and no column (K11). A finding of the check (CLI) had the line of the fact.
- **Cause:** K11.
- **Disabled:** `Rules.PositionOf` searches the source file when the check reports a finding. A type finding gets the line of the type declaration. A use finding gets the first line with the name of the used type, after the declaration. For DLL facts, the test expectations use the declaration line, not the first sequence point. The analyzer of the compile still has exact lines.
- **Ignored tests:** `RuleTests.A_use_that_no_rule_allows_is_a_finding_at_the_line_of_the_use`. It has no source file on disk. `ModelJobTests.A_finding_is_a_line_with_the_file_the_line_and_the_code` is deleted (cleanup PR 1.5): use rules are not checked (#226).
- **Fix needs:** a decision about the position of a use finding (text search, or a line in the facts as a detail).

## F4: files of uses

- **Break:** a relation has no file. All uses of a partial type are in its first path.
- **Ignored test:** `ArchitectureTests.A_partial_type_is_one_type_with_the_facts_of_each_file`.
- **PR 4:** the binding of a partial type has the path of each file (`TypeBinding.Paths`), and a partial type in two instances is a finding (F36). The relations still have no file, so each use is in the first file.
- **Fix needs:** a file for each relation, or a file search for each use finding (see F3).

## F5: member names

- **Break:** the facts have no members (K8).
  - An `expose` relation has no member name. A finding names "a member". The exposures of one target and one access are one finding.
  - A `member-attribute` relation has no member name.
  - The tag `mutable` has no member names. The finding of the trait Immutable says "a field or a setter can change".
  - A `use` relation has no member. The engine cannot give a use to the method that declares it.
- **Ignored tests:**
  - `BadAppTests`: `The_bad_app_has_only_the_known_findings`, `The_bad_app_has_only_the_known_exposure_failures`, `A_public_member_that_exposes_a_use_only_part_gives_UMP020102`, `A_public_member_that_implements_no_framework_interface_gives_UMP020102` (5 cases), `The_loader_gives_a_use_inside_compiler_generated_code_to_the_declaring_method` (5 cases).
  - `VsaAppTests.The_VSA_app_gives_the_finding_of_each_case`: the 3 Immutable cases.
  - `RuleTests.The_immutable_trait_reads_a_nested_type_and_names_the_members`.
- **Fixed:** version 7. The tag `mutable` is a tag object with its members (`MutableTag`), and `expose` and `member-attribute` have the field `member`. `RuleTests.The_immutable_trait_reads_a_nested_type_and_names_the_members` and the 3 Immutable cases of `VsaAppTests` run again.
- **Still ignored:** the 4 exposure tests of `BadAppTests` (5 cases in one of them): `FixtureApps` reads DLL facts, and the DLL reader makes no members. They need the fixture on analyzer facts (B2 removes the DLL reader). `The_loader_gives_a_use_inside_compiler_generated_code_to_the_declaring_method` (5 cases) is deleted with its fixture `ArchiveInvoice` (cleanup PR 1.5): the DLL facts of the fixture have no members, and no rule reads the member of a use (#226).
- **Fix needs:** none in the facts.

## F6: generated files

- **Break:** `paths` holds only the written source files. A type in only generated files has no path, so the check reads it as unplaced. A generated part of a partial type is not a file of the type.
- **Changed test:** `GeneratedFileTests.A_partial_type_with_a_generated_part_is_in_the_folder_of_its_written_file` expects one file.
- **Fix needs:** none, if the design stays. The writer does not write the uses of generated files and the compiler-made members.
- **D1b:** the compile job reads such a type as the facts file check does. A local type with no path gives no kernel, no source type and no concept chain. So its type arguments do not count for `TakenBy<T>()`.

## F7: freshness of library facts

- **Break:** the facts file has no `source` mark. The check cannot see if a library facts file is older than its DLL.
- **Disabled:** a library with no source mark is current (`Freshness.IsCurrent`). The engine still marks the shipped library files on read.
- **Fix needs:** T5 (package files): the place of the facts of a DLL, and its freshness rule.
- **State (CR35):** the facts of each Umpire DLL are next to the DLL: the compile of each `Umpire.*` project writes them, and each bundle package ships `<Bundle>.facts.json` from `src/packages/BundleFacts/`. The stamp hashes the facts files in the bin. No `libraries/` folder.

## F8: architecture selection by kernel

- **Break:** the facts file has no `architecture` field (K14). The check selects the architecture by the Definition/ folder, then by the kernel chain of the app class, then by `umpire.architecture`.
- **Cause:** the kernel chain comes from the facts (`AppKernels`): the type argument of `IAppEntry<T>` and its base chain. A kernel base outside all loaded facts is not in the chain.
- **Disabled:** none.
- **Fixed:** `AppKernels` finds the kernel in all facts files of `State/`, with the local entry first, so the chain of a kernel in another project is complete. A kernel only in a library is its own chain, and the kernel field of a definition names it. Test: `AppKernelsTests`.
- **Fix needs:** none.

## F9: old facts and surfaces

- **Break:** the facts have no surface (Q5). A facts file is old when a source file of the project is newer than the facts file. The analyzer touches a facts file with the same text, so a compile with no fact change keeps it current. MSBuild compiles a project again when the API of a referenced project changes.
- **Removed tests:** the surface tests of `ReferenceTrustTests` (5 tests).
- **Added tests:** `FactsBuildTests` (Package): a new public member of a referenced project compiles the user again; a changed method body does not.
- **Known gaps:**
  - A deleted source file does not make the facts old. A build compiles the project again, so only a check with no build sees the deleted types.
  - The touch time is the end of the compile. A source file that changes during the compile, after Roslyn read it, is older than the facts file.
- **Fix needs:** a decision if the check needs a hash of each source file again (the stamps of PR 5 hash the inputs of a check).

## F10: findings that old data hid

The surface compare marked data as old in many runs on main, so the check lowered errors to warnings. With F9, the check reports these findings as errors.

| Finding | Action |
|---|---|
| Templates: "Pack has types of Architecture at least 1" | Rule disabled in `Pack.cs` |
| Engine: Entries uses `RootConfig` (Umpire.Config) | `ConfigLibraries` added to the Entries rule |

- **Pack rule:** `src/framework/Kernel/Definition/Pack.cs` has `rules.For<Pack>().HasTypes<Definition>().AtLeast(1)`.
- **Cause:** the build job leaves each definition assembly out of its project list (`LoadAppHandler`). So `StateModel.OwnOf` left out the facts of `SamplePack.Definition`, and the Pack instance had 0 types of Definition.
- **Fixed:** `StateModel.OwnOf` keeps the facts file of a project whose folder is a `Definition` folder below the block, also when the job does not name it. The definition project of the block itself, a `Definition` folder below a `Tests` folder and a `Definition` folder in an ignored folder stay out. Test: `ArchitectureShapeTests.A_definition_project_below_the_block_is_own_also_when_the_job_does_not_name_it`.
- **Fix needs:** none.

## F11: kinds of uses

- **Break:** a `use` relation has no kind. The reader gives each use the kind `Type`, and no `TargetMember`.
- **Disabled:** none. No rule reads the kind of a use today.
- **Fix needs:** a kind on `use` only if a rule needs it.

## F12: type place rules

- **Break:** the export writes no place rule. `Definition.Places` is empty, so the engine check `ReferenceCheck.TypePlaces` (`UMP020304`) finds nothing. Since cleanup PR 1.5, `ResolvedDefinition.Places` has the statements of the compiler again, so the framework check `ContentCheck.Places` (`ArchitectureTest`) reads them.
- **Cause:** the type place rules item of the T3 design.
- **Disabled:** `DefinitionExport` writes `[]` for `Places`. The API `rules.Type<T>().OnlyIn<S>()` stays, and the compiler still validates each place rule.
- **Ignored tests:**
  - `ContentPlaceTests.A_derived_attribute_is_an_owned_attribute`.
  - `ContentTests`: `An_attribute_in_another_part_fails`, `A_type_with_two_places_can_be_in_each_of_them`, `Two_place_rules_of_one_type_join_their_places`, `A_use_of_a_type_in_another_part_fails`, `A_base_class_is_a_use`, `The_type_itself_is_not_a_use`, `A_place_rule_of_a_concept_keeps_the_places_under_the_concept`, `The_place_check_reads_a_nested_type`, `A_generic_attribute_matches_its_closed_form`. Three of them expect no finding. They pass with no rule, so they test nothing.
  - `BadAppTests`: `An_attribute_on_a_member_of_another_part_gives_UMP020304`, `A_use_of_an_external_type_in_a_lambda_outside_its_places_gives_UMP020304`.
- **Changed test:** `DefinitionExportTests.Each_statement_of_the_data_has_the_text_of_the_definition` expects an empty `Places` list.
- **Not ignored:** `ContentTests.A_place_rule_of_a_concept_refuses_a_place_outside_the_concept` (the compiler still refuses the rule). `ContentFactsTests` has a place rule, but no test of it fails.
- **Fix needs:** the design of the type place rules item. Then restore the export (`DefinitionExport.Place`, in the history of this PR).

## F13: text of a match finding

- **Break:** a type that matches a part by folder and base type, but that fails the match filter, gets a near-miss text (`UMP020302`):
  - `Takes`: "<Type> matches <Part> by its base type, but takes no <Taken>. Give its base type a <Taken> type argument, or move it."
  - `TakenBy`: "<Type> matches <Part> by its base type, but no <T> takes it. Use it as a type argument of the base type of a <T> type, or move it."
- **Cause:** `Takes<T>()` and `TakenBy<T>()` are part declarations in `Define`. `From.Takes` is not in the rule book.
- **Disabled:** none. The text of the `InSame` finding stays.
- **Changed test:** `MatchTests.A_subject_with_no_type_argument_of_the_concept_fails` expects the near-miss text.
- **Fix needs:** none.

## F14: settings part of a module

- **Break:** the settings type of `Module<TSettings>` binds to the part `Module.Settings`, not to the module part. A use of the settings type is a use of another part. The exposure check (`UMP020102`) found `SettledModule` exposes `SettledSettings` with Public access.
- **Cause:** `Module.Define` adds `Settings` in the module folder with `TakenBy<Kernels.Module>()`. The VSA rule `For<Feature>(Depth.Self).Uses<Feature>(Access.Internal)` allows Internal at most.
- **Disabled:** none. `VsaDefinition` has three rules for the settings part:
  - `For<Module>(Depth.Self).Uses<Module.Settings>(Access.Public).InSame<Module>()`
  - `For<Module.Settings>().Uses<Kernel>().And<MessagesComponent>().And<KernelParts.Messages>().And<UmpireLibraries>()`: the uses of the module top.
  - `For<Module.Settings>().Uses<Module>(Access.Internal).InSame<Module>()`: the settings type can use each part of its own module.
- **Changed test:** the baseline `VsaDecisions.txt` has 269 rows for `Module.Settings`. No row of other parts changed. `VsaAppTests.A_settings_module_with_a_nested_type_and_a_lambda_gives_no_count_finding` also expects `SettledSettings` in `Module.Settings`.
- **Open:** the rules of the other parts (for example `Infrastructure`, `Host`) give their own decisions for `Module.Settings`. A review of these decisions is necessary.
- **Fix needs:** a decision about which parts can use the settings of a module.

## F15: two kinds of TakenBy

- **Break:** `TakenBy<T>()` has two meanings.
  - `T` is a concept: a reverse match. The engine `MatchCheck` gives a finding for a type of the part that no type of `T` takes (`MatchRule.IsReverse`).
  - `T` is a runtime type, for example `Kernels.Module`: a binding filter. A type binds to the part when a type that inherits `T` has it as a type argument. The export writes it as `PartDefinition.TakenBy`. The engine `Places` and the framework `PartOf` read it.
- **Cause:** the plan names `TakenBy<Kernels.Module>()` for the settings part. `Kernels.Module` is not a concept, and the binding must read the types before the parts of the takers are known.
- **Disabled:** none. `Takes<T>()` (concept) is a check only. It does not change the binding.
- **PR 4:** no change. The Architecture binds with the same `Places` code, so both meanings stay.
- **Fix needs:** a decision on one meaning for the binding filters `Takes` and `TakenBy`.

## F16: old definition files in State

- **Break:** the build stops with `UMP030801`: an old `State/Definitions/*.definition.json` has the field `bodyFolder`, but `PartDefinition` does not have it.
- **Cause:** `PartDefinition` has no `BodyFolder` and has the field `TakenBy`. The check reads all definition files of the state folder before the build writes them again. The format number of the definition (2) stays.
- **Fixed:** the reader does not read a definition file of another version (F26), and the version changes with each shape change (F64). The next build writes the file again.
- **Fix needs:** none.

## F17: rules of a base concept

- **Break:** the compiler calls the `Rules` of each declaring level one time. `Module.Rules` runs one time with the scope `Module`, not one time for each kind (`Feature`, `Plugin`). The text of its rules names `Module`, for example "Module(Self) has types of Module exactly 1", not "Module(Self) Under<Feature> ...".
- **Cause:** item 4 of the plan.
- **Disabled:** none. The subjects of the rule are all parts of the kinds of `Module`, so the export gives each part its rule, and the findings stay. Only the rule text changed.
- **Ignored tests:** none.
- **Decided:** the rule text names the rule as the code wrote it, on the base concept. The resolve (`DataResolve`) gives the rule to each part of each kind, so each finding is on the right part. A text for each kind is a change of the finding text (design D2).
- **Fix needs:** none.

## F18: counts of `HasTypes<object>`

- **Break:** the compiler has no `SkipTaken`. Each `HasTypes<object>()` count also counts a type that another type of the set takes as a type argument. Examples: `EveryFormDefinition` `For<Slice>().HasTypes<object>().AtMost(9)`, the Shop test `For<App>(Depth.Self).HasTypes<object>().AtLeast(9)`.
- **Cause:** only the module settings type moves to its own part (`Module.Settings`). Other taken types stay in their part.
- **Disabled:** none. No test and no repository block gives another finding.
- **Fix needs:** if a definition needs it, a `TakenBy` part for the taken types of that count.

## F19: gaps of TakenBy and InSame

- **Break:** the review of PR 2 found these gaps. No test covers them.
  - The `TakenBy<Kernels.Module>` binding filter reads `BaseArguments`, which also holds the type arguments of the interfaces. With `NotesModule : Module<NotesSettings>, IHandler<NoteAdded>`, `NoteAdded` in the module folder binds to `Module.Settings`. The set of taken types is for the whole app.
  - `InSame<T>()` attaches to the last match of the part. `Add<X>().Takes<A>().TakenBy<Kernels.Module>().InSame<Slice>()` puts the group on `Takes<A>` with no error. `TakenBy<T>()` has no constraint on `T`, and a second `TakenBy` of a runtime type replaces the first.
  - A `TakenBy` binding filter has an effect only on a part in the folder of its parent (`InParentFolder`). On a part with its own folder, nothing reports that the filter does nothing.
  - The near-miss text says "by its base type" also for a subject part that binds only by its folder.
  - The framework mirror (`PartOf.IsTaken`) and the export of `PartDefinition.TakenBy` have no direct test.
  - `Levels.CallEach` runs a base level one time, at the first kind. A base-level `Uses` or `Denies` can then come before the rules of another kind, so "the later rule wins" can change. `Module.Rules` has only counts, so no finding changes today.
- **PR 4:** no change. The merged types (F38) have the base relations, but the binding filter still reads `BaseArguments` of each type.
- **Fix needs:** use only the base class arguments for the filter, refuse an `InSame` with no match before it, and report a filter on a part with its own folder.
## F20: option level `.umpireconfig`

- **Break:** the reader resolves each option on the ladder rule entry, part, concept, architecture, `PartOptions.BuiltIn`. `.umpireconfig` is not a level.
- **Cause:** no config key sets an option of a part.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** add the level `.umpireconfig` to the ladder (between the architecture and `BuiltIn`) when a config key sets an option.

## F21: concepts with no facts

- **Break:** the reader gets the base types of a concept from `IConceptChains`. With no chain, the concept matches only itself, so a rule of its base concept does not apply to its parts.
- **Cause:** the facts of a definition project have the base chain of its local types only (F2). The facts of `Umpire.Architecture`, `Umpire.Kernels.Definition` and the VSA definition exist only as the library facts of the package. In this repository (source mode), no State folder has them.
- **Disabled:** the check reads the chains in this order: the definition that the build job loaded (`TypeChains`, through `ExportModelResult.Chains` and `CheckModelCommand.Chains`) or the compilation of the analyzer (`IModelFacts.BasesOf`), if the job gives one, because it is exact. Then the facts files in `State/Facts/`, then the library facts that the engine ships. A concept with no chain gives `UMP030802` "no facts of concept X" (`FactsProblem` with `IsLibrary`).
- **Ignored tests:** none. `DefinitionExportTests.A_concept_with_no_facts_is_a_finding_and_matches_only_itself` tests the behavior.
- **PR 4:** the chain of a concept comes first from the bridge (`StateFiles.Bridge`), if the job gives one, because it is exact. Else it comes from the base relations of the merged types (F38), then from the library facts that the engine ships. The bridge stays, because in source mode no facts file has the chains of the definition concepts:
  - The engine source build has no `libraries/` folder next to `umpire-engine.dll`. Only the pack of `Umpire.Engine` makes the library facts (`$(ArtifactsPath)/engine-bundle/libraries/`).
  - `src/engine/State/Facts/` has only the facts of the engine projects (`Umpire.Engine`, `Engine.Definition`, `umpire-engine`, `Umpire.Engine.Analyzer`, `Umpire.Engine.Versions`). No State folder has the facts of `Umpire.Architecture`, `Umpire.Kernels.Definition` or `Umpire.Vsa`.
  - The outside entries of `Engine.Definition` have only the chain of its own types (`VsaDefinition`, `Definition`, `Concept`, `External`), not the chains of `Feature`, `Slice` or `Module`.
- **Tests:** `LibraryChainTests` (Architecture.Tests) checks rule B (`For<Module>(Depth.Self).HasTypes<Kernels.Module>().Exactly(1)`) with library facts only and no bridge: as State facts of the definition projects (source mode), as library facts written and read as JSON (package mode) and with the pack variant `EcsDefinition`. The test makes the library facts from the DLLs and PDBs of the test output, not from the compile of the package bundles, because the package is not built in process.
- **Source mode:** each `Umpire.*` project writes `<Assembly>.facts.json` next to its DLL, and the check reads it from the bin of the job (`StateInput.Bin`), also in the concept chains. `SourceLibraryTests` loads the engine block with no DLL read and no bridge: no concept is missing its facts.
- **Fixed:** the check reads no bridge. The build job reads the facts next to the DLLs of its bin (`StateInput.Bin`, also `umpire-definitions/`), and the compile reads the facts next to its references and next to the definition DLL as additional files. `TypeChains` is a test helper of the DLL fixtures. `ExportModelResult.Chains`, `CheckModelCommand.Chains`, `CompileChains` and `IModelFacts.BasesOf` are removed.
- **Fix needs:** none.

## F22: compile check with no concept facts

- **Break:** the analyzer does not check the types of a project if a concept of its architecture has no chain. It gives `UMP030807` (info), and the build job checks the types. Example: `Umpire.Cli` in this repository, because its compilation does not reference the definition assemblies.
- **Cause:** F21. With wrong chains, the compile gave false `UMP020101` errors, for example "Host uses Plugin" (Plugin is a kind of Module).
- **Disabled:** `ArchitectureLoader.Load` returns no architecture when `SavedDefinition.NoFacts` is not empty.
- **Ignored tests:** none.
- **PR 4:** the analyzer loads the architecture, then skips the block if `Architecture.NoFacts` is not empty. The behavior does not change, because the bridge stays (F21).
- **Fixed:** the compile has the facts of the concepts (F21), so it checks the types of `Umpire.Cli` with no false finding. The skip stays as a guard for a compile with no facts.
- **Fix needs:** none.

## F23: matches on the part rows

- **Break:** the design names the verb `match` in `rules`. The writer puts each `Takes` and `TakenBy` of a concept on the `matches` list of its part row, with the verb shape (`{"type":"match","concept":3,"filters":[{"type":"in","concept":7}]}`).
- **Cause:** a match is a declaration of the part in `Define` (PR 2). A rule with a concept selection also selects the parts of that concept that do not declare the match.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a decision: keep the match on the part, or give a selection a part path.

## F24: order of the rules

- **Break:** the rule book keeps three lists (use rules, counts, traits). The file has the use rules, then the counts, then the traits, each list in the order of the code. The order of the code across the three lists is not in the file. The type place rules are not in the file (F12).
- **Cause:** `RuleBook.Rules`, `Counts` and `Traits` are separate lists.
- **Disabled:** none. The resolved definition has one `UseRule` for each statement. The export merged two use rules with the same text that were next to each other. The decisions do not change.
- **Ignored tests:** none.
- **Fix needs:** one statement list in the rule book, if the order of the code is necessary.

## F25: definition sources

- **Break:** the file has no `sources`. The definition sources of the check (`BlockSettings.DefinitionSources`, since PR 4 `Architecture.Inputs.Sources`) are the files of the facts file of the definition project (all its files in `<block>/Definition/`). A file that is newer than the facts file has an unknown hash, so it is old. With no definition project, the mark is the definition file, which is always current. Thus the text "the definition file has no sources" does not occur.
- **Cause:** the design removes `sources`.
- **Disabled:** selection (a) (`StateFiles.ByDefinitionFolder`) selects the architecture whose type is a local type of the definition facts, else the architecture that names a local type (a pack, for example `PackDefinition` with the kernel concepts of the pack).
- **Deleted test (cleanup PR 1.5):** `TrustTests.A_block_file_with_no_mark_of_the_definition_gives_warnings`: the marks are never empty by design.
- **Changed tests:** `TrustTests.An_old_definition_file_gives_warnings` sets the write time of the definition file explicitly, before and after the facts file. `SampleState` writes the facts file first, then the definition file one second later.
- **Fix needs:** a decision if a definition from a package needs a mark (the old mark was the definition DLL).

## F26: old definition files

- **Break:** the reader does not read an definition file of another version (`DefinitionData.IsCurrent`). The block has no architecture until the next build writes the file again. This fixes F16.
- **Cause:** the files of version 2 in `State/Definitions` of a local clone.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** none.

## F27: resolved definition in tests

- **Break:** the hand-built resolved definitions of the tests (`Samples.Layers` and the definitions of `FreshDataTests`, `TrustTests`, `ReferenceTrustTests`, `ModelJobTests`) are not a file. The `StateFolder` file `definition.json` keeps the resolved form (format 2). Only tests use it.
- **Cause:** version 3 holds the definition as the code wrote it, not the resolved form.
- **Disabled:** `SampleData` (tests) writes a resolved definition as version 3: full options on each part, the use rules, counts, matches and traits from their entries, and the required counts as `requiredType`. `SampleState` writes the file and a facts file of the definition project with the concepts. `Samples.Layers` is the resolution of `Samples.LayersData`. `FixtureApps`, `ModelRules` and the parity runs use `TypeChains.Resolve` (write version 3, read version 3).
- **Ignored tests:** none.
- **PR 4:** `StateFolder` and its `definition.json` are removed (F34). The tests write the definition file (`DefinitionFile.Write`, or `SampleState` for a hand-built definition) and load it with `StateModel.Load`. `TypeChains.Resolve` is removed; `DefinitionExportTests` has its own `Resolve`.
- **Fix needs:** none.

## F28: gaps of the parity oracle

- **Break:** the parity tests compare some parts of the resolved definition only as text or as a count. These are the count subjects, the counted parts, the groups of the required counts, the match subjects, the taken parts, the group parts of a match, the trait subjects, the part position of a `NameRule` and `IsApp`. A wrong part with the same text or the same count is not found.
- **Cause:** the oracle compares the old export and `DataResolve` by text where the two use different part objects.
- **Disabled:** none.
- **Ignored tests:** none. No test compares `MergedChains` or `CompileChains` with `TypeChains` on a real definition.
- **Closed:** the parity oracle (`ParityTests`, `DllRun`, `FactParity`) is removed with the DLL reader of the product (B2). `ParityBuildTests` (F39) compares the findings of two product checks instead.
- **Fix needs:** none.

## F29: group key of a match

- **Break:** `DataResolve` groups the matches by the full `TypeName` of the concept. The `Compiler` groups them by `Match.ToString()`, which has short names. Two concepts with one short name are one group in the `Compiler` and two groups in `DataResolve`.
- **Cause:** the port uses the full name, the old code uses the text.
- **Fixed:** the `Compiler` groups the matches by `MatchKey`: the concept type of the part, the direction, the taken type and the group type. The text of the first match is the rule text. Test: `MatchTests.Two_concepts_with_one_short_name_are_two_match_groups`.
- **Fix needs:** none.

## F30: concept options from the first part

- **Break:** `DefinitionExport` writes the modifiers of a concept from the first part of each concept type. A `Configure` that reads the state of the instance can give other options to other parts of the same type. The other parts then get the options of the first part.
- **Cause:** version 3 keeps the concept options once for each type.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a rule that `Configure` reads no instance state, or the options of each part on its row.

## F31: scope filters in the file

- **Break:** the rules of the file hold the `Under<Scope>` filters that `RuleBook.InScope` adds. The file holds the rules after this step, not the rules as the code wrote them.
- **Cause:** the export reads the rule book after `InScope`.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a decision if the file keeps the scope as a filter or as a field of the scope.

## F32: missing nullable fields

- **Break:** `RecordField` accepts a missing field for each record parameter with a nullable value type. This applies to all records that `JsonReader` reads, also the records of the facts files. A facts file with a missing nullable field reads as null and gives no error.
- **Cause:** version 3 leaves out `kernel`, `takenBy` and the group of a name pattern when they have no value.
- **Decision:** a missing nullable field reads as null. Each writer leaves out a `null` (rule 3 of "Versions and stable write" in `docs/data-model.md`), so a missing nullable field is the normal form of a file. A reader fails on an unknown field and on a missing field that is not nullable.
- **Ignored tests:** none.
- **Fix needs:** none.

## F33: hashes of the definition files

- **Break:** `DiskFiles.Mark` makes the hash of each definition source file at each run. The check does not read this hash. A source that is newer than the facts file gets an unknown hash. Each other source has the write time of the same run, so `IsCurrent` stops at the write time.
- **Cause:** `DefinitionSources` uses the general mark of a file.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a mark with the write time only, if the hash time is a problem on a large definition.

## F34: T1 hand-over done: block.json, BlockSettings and the old layout removed

- **Break:** the old layout is removed: `StateFolder` (`artifacts/umpire`, `definition.json`, `block.json`, `libraries/`), `BlockSettings`, `SnapshotPlace`, `AppModels`, `SnapshotLoad`, `BlockExport`, `BlockInput` and `StateCheck.Run(StateFolder)`. `Architecture.Settings` is `Architecture.Inputs.Config` (`CheckConfig`) and `Architecture.Inputs.Sources`.
- **Cause:** the plan of PR 4 (item 5). Only tests used the old layout.
- **Disabled:** none. `FactsFile.Save` replaces `StateFolder.SaveFacts` (the writer of the analyzer). `StateInput.Config` gives a check config for one load (the tests use it for the severities and the folder aliases).
- **Moved tests:** each test of the old layout uses the `State/` layout through one helper, `StateBlock` (`tests/Engine.Tests/Model/StateBlock.cs`, linked into Architecture.Tests). `TempState`, `FixtureApps`, `CheckedApp`, `ModelRules`, `DllRun` and `ModelRun` (parity) use it.
- **Removed tests:** `StateFolderTests` (`The_default_folder_is_in_the_intermediate_output_of_the_block`, `One_setting_moves_all_saved_files`, `The_state_folder_is_found_from_a_folder_below_the_block`): the old layout does not exist. `RootConfig` tests (`StateConfigTests`) cover the State folder.
- **Changed tests:**
  - `StateFileTests`: the tests of the facts file writer moved here from `StateFolderTests`. `A_reader_waits_for_a_writer` has the cases `architecture` and `facts file` (no `block`).
  - `ArchitectureTests.A_missing_facts_file_is_a_problem_and_does_not_stop_the_load` names the projects with `StateInput.Projects`.
  - `ArchitectureTests.A_bad_facts_file_is_a_problem_and_does_not_stop_the_load` loads with no project list. With the list, the bad file also gives "the facts file does not exist".
  - `RuleTests.A_severity_of_the_block_replaces_the_severity_of_the_rule` gives the severity with `StateInput.Config`.
  - `DefinitionExportTests.The_block_file_has_the_severities_of_the_config` is `The_check_config_has_the_severities_of_the_config_file` (`StateModel.Config`).
  - `ArchitectureRuleTests.The_engine_reads_the_nearest_config_file_above_the_block_folder` uses `StateModel.Config`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F35: two base types of one type in the facts

- **Break:** the architecture merges the types of all facts files into one entry for each full name and assembly (`Architecture.MergedTypes`). The entry with source files (the local entry of the project of the type) is complete: its base and its interfaces are the values of the type, and `Base == null` is `System.Object`. An outside entry does not override or fill a local entry. Only outside entries merge with each other: the entry with more data wins, and an empty value takes the other value. Two different base types do not stop the load. They give a `BaseConflict` (`Architecture.BaseConflicts`), and the check gives `UMP030803` (`DataCodes.OldFacts`): "The facts of <Type> (<Assembly>) have two base types: <A> in <project> (<file>) and <B> in <project> (<file>). The check uses <A>. One facts file is old." The local value wins. Two local entries of one type: the first entry wins, and the check gives the same finding. The analyzer gives the finding only for a type of the project or of a referenced project.
- **Cause:** each facts file writes the base of each outside type that one of its types derives from (`FactsWriter.Outside`). If project A changes the base of a type, the facts file of project B keeps the old base until B builds again. A multi-target `#if` base gives two bases at each build too. A throw stops the check of the block and the save of the facts of A.
- **Disabled:** the merge compares only the target of the direct base relation. It does not compare the type arguments, the tags or the interfaces, because an outside entry has fewer tags and relations than a local entry. A local entry with no base and an outside entry with a base give no finding.
- **Tests:** `ArchitectureShapeTests.The_local_entry_of_a_type_wins_over_an_outside_entry_and_takes_no_value_from_it`, `Two_outside_entries_of_one_type_merge_their_values`, `An_old_base_in_an_outside_entry_is_an_old_facts_finding_and_the_local_base_wins` and `Two_old_bases_in_outside_entries_are_an_old_facts_finding_and_do_not_stop_the_load`.
- **Ignored tests:** none.
- **Fix needs:** none. A merge of the tags needs a design if a rule reads the merged tags.

## F36: partial type in two instances

- **Break:** a partial type with files in two instances (two parts, or two values of a group, for example two slices) gives `UMP020207` (`RuleCodes.SplitType`, `LocationCheck`): "<Type> has parts in two instances: <a> and <b>. Move the parts to one instance." A generated file and a file outside the block do not count.
- **Cause:** the partial types item of the plan. Before PR 4, the first file placed the type, and the other files gave no finding.
- **Disabled:** none. The type keeps the placement of its first file.
- **Tests:** `ArchitectureShapeTests.A_partial_type_with_parts_in_two_instances_is_a_finding` and `A_generated_part_of_a_partial_type_does_not_count`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F37: dead code after the Definition

- **Break:** PR 4 removes the code that nothing reads after the change:
  - `ProjectFacts.MadeAt`, `ProjectFacts.HasFriends`, `FileFacts.Hash` and `FileFacts.Modified`: the v5 facts file has no such field. The analyzer does not compute a file hash, and `StateFile` compares the full text (no `madeAt` step).
  - `LibraryType` and `LibraryExport.Of(string, FileMark?, IEnumerable<LibraryType>)`: only `LibraryExportTests` used them.
  - `DefinitionSources` (Export): only `FixtureApps`, `DllRun` and two tests used it. The definition sources come from the facts of the definition project (F25).
  - `TypeChains.Resolve`: only tests used it.
  - `FactsConceptChains`: `MergedChains` replaces it and keeps its order rule and its keys (F38). `MergedChainsTests` replaces `FactsConceptChainsTests`. The two format error cases of `DefinitionData.Read` move to `DefinitionFileTests`.
  - `FactsProblem.IsState` and the unknown state step of `ProjectTrust`: only `SnapshotLoad` made such a problem.
  - `SavedDefinition` holds only the name, the file and the data. The load resolves the data (F38).
- **Cause:** the added scope of PR 4: remove each old path that the Architecture makes unused.
- **Removed tests:** `LibraryExportTests.A_library_type_has_its_bases_and_its_outer_type`, `DefinitionExportTests.The_definition_sources_have_each_file_of_the_definition_folder_and_are_unknown_after_the_DLL`, `DefinitionExportTests.The_definition_sources_of_a_pack_have_the_packed_definition`.
- **Changed tests:** `StateFileTests.A_facts_file_with_the_same_facts_is_not_written_again` writes the same facts file two times (no `MadeAt`).
- **Ignored tests:** none.
- **Fix needs:** none.

## F38: concept chains from the merged facts

- **Break:** the load resolves the definition data (`DataResolve`), not `SavedDefinition`. The resolve adds the required counts (`DataCounts.Required`) and expands the rules of a base concept. `Architecture.Inputs.Definition` keeps the data as written, and `Architecture.Definition` is the resolved form. `Architecture.NoFacts` lists the concepts with no chain.
- **Cause:** items 3 and 4 of the plan.
- **Disabled:** the chain of a concept comes from `MergedChains`: the bridge first, if the job gives one, because it is exact. Else the base relations of the merged types (all facts of the load and the facts files of the other facts files in `State/`, also of a project that an own project references as a library, for example the definition project of the block), then the library facts that the engine ships. `MergedChains` finds a merged type by full name and assembly first, then by full name only, so the result does not depend on the order of the facts files. The bridge stays (F21).
- **Tests:** `ArchitectureShapeTests.The_definition_keeps_a_required_type_as_written_and_the_load_adds_its_count`, `The_chains_read_the_facts_of_the_definition_project_that_an_own_project_references`, `MergedChainsTests`, `LibraryChainTests` (F21).
- **Ignored tests:** none.
- **Fixed:** the chains come from the merged types and the facts next to the DLLs, with no bridge (F21).
- **Fix needs:** none.

## F39: parity runs on the State/ layout

- **Break:** `DllRun` and `ModelRun` (`tests/Engine.Tests/Model/Parity/`) write the `State/` layout with `StateBlock`. `ModelRun` still gives the folder to the analyzer with the MSBuild property `UmpireCheckState`, which the analyzer does not read.
- **Cause:** the old layout is removed (F34). `ParityTests` was already ignored ("State/ layout: parity fixture needs a rewrite").
- **Ignored tests:** none.
- **Fixed:** `Rules.Tests/ParityBuildTests` (category `Package`) builds the Shop workspace with code that breaks rules, with the hook off (`-p:UmpireEngine=false`), and runs `jobs check` on the same `State/` and bin. The findings of the type check of the compile and of the job are the same. The old Parity tests are removed (#482).
- **Fix needs:** none.

## F40: edge cases of `UMP020207`

- **Break:** the split check (`LocationCheck`, `RuleCodes.SplitType`) has these edge cases:
  - A file at the root of the block has the top part path `""`. The finding text then has an empty instance name.
  - `InBlock` can set `PlaceProblem` (`UMP020203`) from the second file of a partial type only.
  - A checked-in generated partial file outside the output folders counts as a part. Only a file that the compiler marks as generated does not count.
- **Cause:** the check reads the placement of each source file of the type. It does not compare the files with the output folders.
- **Fixed:** the finding text names the root instance "the block root". `AppType.AddPlaceProblem` keeps the place problem of each file of a type once, so the problem of one file does not replace the problem of another file.
- **Tests:** `ArchitectureShapeTests.A_partial_type_with_all_parts_in_one_instance_is_not_a_finding`, `A_part_at_the_root_of_the_block_names_the_root_instance`, `The_place_problem_of_each_file_of_a_type_stays_once`, `A_part_outside_the_block_in_an_ignored_folder_or_in_an_inner_block_does_not_count` (3 cases).
- **Ignored tests:** none.
- **Fix needs:** none.

## F41: order of the full-name lookup in `MergedChains`

- **Break:** `MergedChains` finds a concept with no assembly by its full name (`byName`). If two merged types have one full name and the same data level, the first entry stays. The result then depends on the order of the facts files.
- **Cause:** the lookup replaces an entry only if the new entry has more data (`MergedData`).
- **Fixed:** for equal data levels, the lookup keeps the type with the first assembly name in ordinal order.
- **Tests:** `MergedChainsTests.Two_facts_files_with_one_full_name_give_the_chain_of_the_assembly_in_each_order`, `A_name_with_no_assembly_gives_the_chain_of_the_first_assembly_by_name_in_each_order`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F42: full load before the NoFacts step in the analyzer

- **Break:** on each compile, the analyzer (`ArchitectureLoader.Load`) runs the full `StateModel.Load` (the merge of all facts files in `State/`) before it examines `Architecture.NoFacts`. If the load throws, the analyzer gives `UMP030801` and not the `NotInScope` information.
- **Cause:** the concept chains come from the merged facts, so the NoFacts list is known only after the merge.
- **Disabled:** none.
- **Tests:** none.
- **Ignored tests:** none.
- **Fix needs:** a measure of the load time on a large `State/` folder. If the time is too long, compute the chains before the full load, and give the `NotInScope` information also when the load fails.

## F43: no test of the shipped `libraries/` step

- **Break:** the "package" case of `LibraryChainTests` gives the library facts as `StateInput.Libraries`. No test reads the library files that the engine ships (`StateModel.Library`, the third step of `MergedChains`).
- **Cause:** the test assembly folder has no `libraries/` folder.
- **Disabled:** none.
- **Tests:** none.
- **Ignored tests:** none.
- **Fix needs:** a test that copies the library files to a `libraries/` folder next to the engine DLL, or a seam that gives the folder.
- **State (CR35):** the `libraries/` folder and `UmpireLibraryPass` are gone. `FeedContentTests` checks that each bundle package holds its facts file next to its DLL.

## F44: run stamp and `UMP030201`

- **Break:** the run stamp is removed: the operations `FindChanges` and `WriteStamp`, `InputHash`, `StampFile`, `ChangesResult`, `RunOptions.RunStamp`, `RunOptions.Inputs`, the files `State/Stamps/run-<hash>.stamp` and `<bin>/.umpire-check`, and the code `UMP030201`. A build with no change gives `UMP030202` for each block, not one `UMP030201`.
- **Cause:** item 5 of the plan. The block stamp is the one skip step.
- **Disabled:** none. `Umpire.Codes.props`, `CodeTests` and the rules table of `architecture-engine.md` do not list `UMP030201`. `FindBlockStampCommand` is the operation of group 2 (`IOperationGroup`), so `UMP030202` keeps its number. The operation runs for each block after Blocks (group 3).
- **Removed tests:** the `ChangesTests` cases of the run stamp and of `InputHash`: `A_stamp_with_the_same_inputs_stops_the_check`, `A_dll_in_the_definitions_folder_changes_the_input_hash`, `A_new_DLL_in_a_reference_folder_changes_the_input_hash`, `The_input_hash_does_not_read_an_ignored_folder`, `A_change_in_a_version_file_above_the_block_changes_the_input_hash`, `A_project_file_in_an_ignored_folder_does_not_change_the_input_hash`, `Other_run_options_give_another_hash`.
- **Changed tests:** `RunEngineTests.Run` has no `keepStamp` and deletes no stamp. `The_build_job_runs_with_only_the_bin_and_the_block` deletes the block stamps of Notes. `DefinitionFindingTests` deletes the stamps of the Blocks fixture before each test: a bin with no definition DLL does not stop the skip (F46). `With_fail_fast_a_step_that_throws_stops_the_run` uses a `.umpireconfig` that is not TOML: FindChanges threw on a missing bin, and FindBlocks does not. `Net8EngineTests` and `UmpireToolTests` (`*.stamp`) and `NotesConsumerTests` (`UMP030202`) do not name the run stamp.
- **Ignored tests:** none.
- **Fix needs:** none.

## F45: one stamp for each checked folder

- **Break:** the block stamp file is `State/Stamps/<path>.stamp`, with the folder path relative to the job root (see F49). The file is one JSON object `{"path","value"}` that `StampFiles.Write` writes with `StateFile.Save`. `BlockHash.View`, `BlockHash`, `BlockDlls` and the old `BlockStamp` are removed. Before the compare, the Changes operation deletes each stamp whose folder does not exist (`StampFiles.Clean`).
- **Cause:** items 1, 3 and 4 of the plan. The old file name was a hash of a view, so old files stayed in `State/Stamps/`.
- **Disabled:** none. Old stamp files with a hash name have no `path` field. The read gives no stamp for them, and the clean step does not delete them. Delete them by hand.
- **Removed tests:** `BlockStampTests.The_block_hash_reads_the_content_of_a_dll_and_not_its_bin`, `A_change_in_the_dll_of_the_definition_or_a_shared_dll_changes_the_block_hash`, `The_dlls_of_an_app_block_have_the_kernel_definition_and_its_references` (no DLL input).
- **Tests:** `BlockStampTests.Two_writes_give_one_file_with_a_name_from_the_folder_path`, `The_stamp_of_the_root_folder_is_root_stamp`, `The_clean_step_deletes_the_stamp_of_a_folder_that_does_not_exist`, `A_stamp_that_cannot_be_read_is_no_stamp`; `ChangesTests.A_check_with_no_finding_writes_the_root_stamp_with_the_path_of_the_folder`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F46: stamp inputs

- **Rule:** the stamp hashes each input that the check of the block reads. A false skip (the findings change, and the hash does not) is a bug. A false check again is only a cost (F52).
- **Inputs:** the engine (the entry assembly MVID and the content hash of each `Umpire*.dll` next to the engine), the run (used block or not, `--skip`, references, ignored folders, project checks), the check entry, the definition file, all facts files in `State/Facts/` with no `root` value and the shipped `libraries/*.json`, the `.umpireconfig` files of the block, below the block (F61) and of the job folder, and the bin inputs: the content of the app DLLs of the block, of each bin DLL with a definition type or the check entry assembly, and of each DLL in `umpire-definitions/`, the Umpire versions of the project files and of `*.deps.json`, and the definition folders with source below the block. CRLF counts as LF. A file that cannot be read gives a new random value.
- **Paths:** the facts hash has no `root` value, and each config name and path is relative to the job root, so a stamp in git matches in another clone, worktree or CI.
- **No State folder:** no skip and no stamp write. The old fallback folder `artifacts/umpire-checks/` is removed. `SpikeRunTests` (a fixture with no `.umpireconfig`) now expects no stamp and no `UMP030202`.
- **Race:** the write keeps the inputs that the compare read, and reads again only the definition file. So a facts file that a parallel compile writes during the check gives a check again at the next run.
- **Not inputs:** the mode and the outer `--block`.
- **Tests:** `ChangesTests.A_change_of_each_input_changes_the_value`, `The_line_ends_of_a_file_do_not_change_the_hash`, `The_root_field_of_a_facts_file_does_not_change_the_hash_and_the_types_do`, `A_change_in_the_facts_of_another_block_changes_the_inputs`, `A_change_in_an_umpireconfig_file_of_the_job_changes_the_inputs_and_its_name_is_relative`, `A_change_in_a_definition_dll_a_definition_folder_or_the_umpire_version_changes_the_inputs`, `The_engine_build_has_each_umpire_dll_next_to_the_engine`, `With_no_state_folder_there_is_no_stamp_folder_and_no_root`, `Another_mode_does_not_stop_the_skip`. The race has no test in process. `DefinitionBuildTests.The_definition_of_a_nested_root_project_is_not_a_definition_of_the_outer_project` covers a new definition folder in a build.
- **Ignored tests:** none.
- **Fix needs:** none.

## F47: target of the stamp

- **Break:** the plan names "the target" as an input and does not define it. The build uses the check entry of the block (`BlockEntry.Key`: `App`, or the form and the definition type).
- **Cause:** the facts files already hold the target framework, so the target framework adds nothing.
- **Disabled:** none.
- **Ignored tests:** none.
- **Decision:** the target is the check entry of the block. The target framework is in each facts file, so the stamp reads it through the facts.
- **Fix needs:** none.

## F48: definition file of the stamp

- **Rule:** the definition file is an output of the last check, so a change of the definition in another block does not reach it before the check. The stamp therefore also hashes the definition inputs: the facts of the definition projects (all facts files, F46) and the content of the definition DLLs that the job loads (the check entry assembly, each bin DLL with a definition type and `umpire-definitions/*.dll`).
- **Selection:** the compare and the write select the file with `StateModel.DefinitionNameOf` (definition folder, kernel, `umpire.architecture`, else the definition type of the check entry). The write reads only this file again after ExportModel, so the value has the file as the check wrote it.
- **Disabled:** none. If the selection finds no file, the definition input is empty.
- **Ignored tests:** none.
- **Fix needs:** none.

## F49: stamp names and the job root

- **Rule:** all stamp paths use the job root: the folder of the root config of the job folder, else the folder above `State/`. A used block with its own root config gets its path from the job root too, so two blocks cannot both be `root.stamp`, and the clean step resolves each path against the job root.
- **Names:** a path with only letters, digits, `_`, `-`, spaces and `/` gives a name with `.` for each `/`, for example `src.engine.stamp`. Each other path (a `.` in a folder name, `..` segments, another drive, the folder name `root`) also gets `-` and 8 hex characters of the SHA-256 hash of the path, for example `...packs.Vsa-<hash>.stamp`. A character that a file name cannot have becomes `_`. The compare uses the saved `path` and `value`.
- **Tests:** `BlockStampTests.A_dot_in_a_folder_name_and_a_slash_give_two_stamp_names`, `A_path_outside_the_root_or_named_root_gives_a_plain_file_name_that_is_not_root_stamp`, `A_used_block_with_its_own_root_config_gets_the_path_from_the_root_of_the_job`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F50: stamp reads in the Model module

- **Break:** the stamp code of the Changes module cannot use the State files of the Model module (`UMP020101`). The Model module has the commands `ReadStampCommand` (`StampState`: the file, the path, the saved stamp and the input hashes) and `SaveStampCommand`, with `StampScope` and `StampFiles` in `Model/Infrastructure/Files/`. `StampRecord`, `StampInput` and `StampState` are in `Model/Domain/Shared/` with the namespace `Umpire.CheckModel`, because `JsonReader` reads only the records of that namespace.
- **Cause:** the VSA rules of the engine definition.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** none.

## F52: cost of the stamp inputs

- **Break:** the stamp hashes all facts files in `State/Facts/`, so each compile in the root that changes a facts file checks each block again at the next run. The DLL content and the used flag are inputs, so two bins with other DLLs of a block, or a root run and a used run of one block, do not share a stamp.
- **Cause:** correctness before speed (F46). The check merges the facts of all blocks (`StateModel.Load`: own, other, library and rest facts).
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a list of the facts files that the load of a block reads. Then hash only these files.

## F53: source files with no compile

- **Break:** the stamp does not hash the source files and the project files of the block. The check compares them with the facts (old facts). A run of `jobs build` with no compile after a source change can skip a block.
- **Cause:** the build hook always runs after the compile, and the compile writes new facts. Only a manual `jobs build` with no build has this case.
- **Disabled:** none.
- **Ignored tests:** none.
- **Decision:** accepted. A build compiles the project first and writes new facts, so the normal path does not skip. A manual `jobs build` with no compile is a rare case.
- **Fix needs:** none.

## F60: old state folders

- **Break:** the check reads only `State/Definitions/<Name>.definition.json` and `State/Facts/<Project>.facts.json`. It does not read `State/Architectures/` or `State/Snapshots/`, and it does not delete them.
- **Cause:** the names of the definition files and the facts files.
- **Disabled:** none. The next build writes `State/Definitions/` and `State/Facts/`.
- **Ignored tests:** none.
- **Fix needs:** delete the old folders by hand in each consumer.

## F61: new inner block and the outer stamp

- **Rule:** the stamp of a block hashes each `.umpireconfig` below the block (`SourceFiles.ConfigFiles`, ignored folders left out). The name of each input is the path relative to the job root, so the set of inner block folders is an input too. A new, changed or deleted inner `.umpireconfig` checks the outer block again.
- **Cause:** before the fix, the stamp read only the root and block `.umpireconfig` and the configs of the job (F46). A new inner block did not stop the skip, and `UMP020401` did not come.
- **Disabled:** none.
- **Tests:** `ChangesTests.A_new_umpireconfig_file_of_an_inner_block_changes_the_inputs`. `RunEngineTests.An_unmarked_block_in_a_part_folder_gives_UMP020401` and `A_severity_of_none_in_the_umpireconfig_of_the_block_turns_a_rule_off` do not delete the Notes stamps.
- **Ignored tests:** none.
- **Fix needs:** none.

## F62: names that stay for the package work

- **Break:** none. These names stay: the namespace, assembly and project `Umpire.Architecture` (`src/architecture/`), the config key `umpire.architecture`, the `AssemblyMetadata` key `Umpire.Architecture`, `RootConfig.ArchitectureKey`, and the test bases `ArchitectureTest<TDefinition>` and `VsaArchitectureTest`.
- **Cause:** the package and assembly rename goes with the work on the package files.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** the package and assembly rename with the package files work.

## F63: name clashes of the renames

- **Break:** four names clash.
  - `Umpire.Architecture.Definition` (the base) and `Umpire.Architecture.Blocks.Definition` (the root record): a file that imports both namespaces uses an alias, `using Definition = Umpire.Architecture.Definition;` or `using DefinitionRoot = Umpire.Architecture.Blocks.Definition;`. `Umpire.CheckModel.Definition` (the resolved data) keeps its name, and a file that imports `Umpire.CheckModel` and `Umpire.Architecture` uses the same alias.
  - `Facts` is the plugin namespace, so the record of the facts of one project is `ProjectFacts`, and the analyzer class that was `ProjectFacts` is `CompileFacts`.
  - `DllFacts` is the record of the facts of a DLL, so the step that makes project facts from DLL facts is `DllProjectFacts`.
  - `FactsFile` is the static writer and `StateLayout.FactsFile` gives the path. A test helper with one argument is `FactsFileOf`.
- **Cause:** the approved renames.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** none.

## F64: field `id` of a part row

- **Break:** the part row of the definition data has the field `id` (`DataPart.Id`), not `path`. The version is 4. The reader refuses each other version ("The definition data has the version 3. This tool reads 4."), so an old file gives a format error until the next build writes it again.
- **Cause:** the part id is not a folder path. The stamp keeps its field `path`, because it is a folder path.
- **Decision:** version 4, because the shape of a part row changed.
- **Disabled:** none.
- **Changed tests:** `DefinitionTextTests.The_text_has_the_version_and_no_rule_text_and_no_rule_ID` checks that no rule row has an `id`. `DefinitionFileTests.A_bad_architecture_file_gives_a_format_error` changes the field `id`. `DefinitionTextTests` expects `"version":4`.
- **Ignored tests:** none.
- **Fix needs:** none.

## F65: switch `UmpireSaveFacts` for a consumer

- **Break:** the analyzer reads `build_property.UmpireSaveFacts`, but `Umpire.Facts.targets` did not list `UmpireSaveFacts` in `CompilerVisibleProperty`. Thus `-p:UmpireSaveFacts=false` had no effect for a consumer. `UmpireSaveSnapshot` had the same gap before PR 6.
- **Fix:** `Umpire.Facts.targets` adds `UmpireSaveFacts` to `CompilerVisibleProperty`. When the property is not set, the value is empty, and the analyzer uses the compiler process rule.
- **Disabled:** none.
- **Tests:** `AnalyzerTests` sets `build_property.UmpireSaveFacts` in the options of the analyzer. `FactsBuildTests.A_build_with_UmpireSaveFacts_false_writes_no_facts_file` runs a consumer build with `-p:UmpireSaveFacts=false` and finds no facts file.
- **Ignored tests:** none.
- **Fix needs:** none.

## F66: cost of the inner config walk

- **Break:** none. Each read of a stamp walks the full folder tree of the block to find the `.umpireconfig` files (`SourceFiles.ConfigFiles`, F61). The walk skips only output folders, folders that start with `.` or end with `~`, and `artifacts`. It does not skip `node_modules`, `Library/`, `Packages/` or `umpire.check.ignored_folders`.
- **Effect:** a large block gives a slow stamp read. A `.umpireconfig` in an ignored folder is a stamp input, so a change to it checks the block again. This is a cost only: it never causes a wrong skip.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** use the ignored folders of the block in the walk, or keep the list of inner blocks from the Blocks operation.

## F67: hand-over to vsa-unity: old state names

- **Break:** vsa-unity can read `State/Snapshots/`, `*.snapshot.json` or `build/Umpire.Snapshot.targets`. PR 6 renames them, and the engine does not read the old names (F60).
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** vsa-unity follows the migration list below: `State/Facts/`, `*.facts.json`, `build/Umpire.Facts.targets`, `State/Definitions/` and the new type names.


## F68: used blocks with no facts

- **Break:** the bin read takes the source files of a DLL from the facts files in `State/Facts/`, not from its PDB. Some compiles write no facts file (`FactsScope.SkipReason`): a project outside the scope of the root `.umpireconfig`, a project with no reference to Umpire, and a project with all its source folders in ignored folders (default `Library/`, `Packages/`). The search finds no block for these DLLs. A build with no compile (CoreCompile skipped) after the facts files were deleted also finds no app DLL (`NoAppAssembly` of LoadApp). In this repository, the build of `src/engine/` now finds only `src/engine/` and `src/engine/Versions/`. Before, it also found `src/architecture/`, the framework blocks and `src/packs/Vsa/`.
- **Disabled:** the load and the definition export of these used blocks. Their model check already did not run: `StateCheck` skips a block with no facts file.
- **Ignored tests:** none.
- **Fix needs:** decide if a used block outside the `State/` scope writes facts (a `.umpireconfig`), or gives a finding.

## F69: PDB sources in the tests

- **Break:** most fixtures of `Engine.Tests` and `Architecture.Tests` have no `.umpireconfig`, so their compile writes no facts file. The bin read finds no source file for them. `Notes` has facts: `StateSourcesTests` reads them.
- **Disabled:** none. `PdbSources` (`tests/Engine.Tests/PdbSources.cs`) reads the PDBs of the test bin and gives the same source data to the bin read. The engine tests register it in place of the bin source. `SourceRootTests` went with the source root (PR B2-5).
- **Ignored tests:** none.
- **Fix needs:** facts files for the fixtures, then the tests read them and `PdbSources` goes.

## F70: flaky CLI build tests

- **Break:** in one full run of the B2-2 branch, `ANet8AppWithAPackVariantBuilds` and `ScaffoldedAppBuildsAndRuns` (`tests/Cli`) failed in 58 ms and 30 ms, before a build could start. A second run of the two tests passed. In the full run of B2 PR 3, `ADefinitionInTheAppNamesEachLayerWithNoFullName` and `NewAppWithNoModuleBuildsOnlyToArtifactsAndRuns` failed in the same way and passed on a rerun. The probable cause is a setup race (feed or workspace lock), not a change of B2.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** find the shared state of the two tests, and make the setup safe in a parallel run.

## F71: consumer DLLs with structure

- **Break:** ExportModel reads no External DLL and no PDB now. A DLL that an `External` names gets source paths only from its library facts: `<Assembly>.facts.json` next to the DLL (the `Umpire.*` projects of this repository) or `libraries/` of the engine package. A consumer DLL with a placed block, for example `Game.Shared.dll` in a reference folder, has neither. Its types bind to the `External` part (`Places.Outside`), so the rules on the body parts of its placed block give no finding.
- **Disabled:** the body binding of a consumer DLL with structure. This is decision Q1 of the T5 plan: an outside DLL is one block. Before, ExportModel read its PDB, and a PDB that did not read gave `UMP030802`. Now no warning tells that the DLL has no source paths.
- **Ignored tests:** none.
- **Fix needs:** a way for a consumer DLL to ship its library facts, or a warning when an `External` DLL loads only with no source path (`FactsSet.Pathless`).
- **State (CR35):** by design. The Umpire packages ship their facts next to each DLL, so their placed blocks bind. A DLL with no facts file binds as one block to its `External` part.

## F72: old definition file in the compile

- **Break:** the analyzer touches each facts file at each compile, so the facts file of the definition project is newer than the definition file after each rebuild. The check marked the definition file old (`UMP030803`) for that reason, also with no change.
- **Fixed in part:** the definition file is old only when a source file or the project file of the definition project is newer than it (`StateModel.DefinitionSources`). A rebuild with no change gives no `UMP030803`.
- **Gaps:** a deleted or moved source file (a move keeps the write time) and a change in a referenced project or a package change the definition, but no file is newer. The compile then reads the old definition file until the build job writes it again, and its findings stay errors.
- **Tests:** `TrustTests.A_definition_source_newer_than_the_definition_file_gives_warnings_and_a_rebuild_with_no_change_does_not`.
- **Fix needs:** a hash of the facts text of the definition project in the definition file (a field of the definition data, version 5), compared on read.

## Migration list for consumers

| Old name | New name | Kind |
|---|---|---|
| `Umpire.Architecture.Architecture` | `Umpire.Architecture.Definition` | type |
| `Umpire.Kernels.Architecture<TKernel>` | `Umpire.Kernels.Definition<TKernel>` | type |
| `Umpire.Architecture.ArchitectureConfig` | `Umpire.Architecture.DefinitionConfig` | type |
| `Umpire.Vsa.Definition.VsaArchitecture` | `Umpire.Vsa.Definition.VsaDefinition` | type |
| `Umpire.Vsa.Definition.VsaArchitecture<TKernel>` | `Umpire.Vsa.Definition.VsaDefinition<TKernel>` | type |
| `Umpire.Kernels.PackArchitecture` | `Umpire.Kernels.PackDefinition` | type |
| `Umpire.Kernels.KernelArchitecture`, `ComponentArchitecture`, `MessagesArchitecture`, `ApiArchitecture` | `KernelDefinition`, `ComponentDefinition`, `MessagesDefinition`, `ApiDefinition` | type |
| `Umpire.Architecture.ResolvedArchitecture` (property `Architecture`) | `Umpire.Architecture.ResolvedDefinition` (property `Definition`) | type |
| `<Name>Architecture` (the definition class of an app or a pack, for example `EcsArchitecture`) | `<Name>Definition` | type |
| `Block<TArchitecture>` | `Block<TDefinition>` | type parameter |
| `IOwnedBy<TArchitecture>`, `ArchitectureTest<TArchitecture>`, `VsaArchitectureTest<TArchitecture>` | `IOwnedBy<TDefinition>`, `ArchitectureTest<TDefinition>`, `VsaArchitectureTest<TDefinition>` | type parameter |
| `Umpire.CheckModel.AppModel` | `Umpire.CheckModel.Architecture` | type |
| `Umpire.CheckModel.Snapshot` | `Umpire.CheckModel.ProjectFacts` | type |
| `Umpire.CheckModel.LoadedSnapshot` (property `Snapshot`) | `Umpire.CheckModel.LoadedFacts` (property `ProjectFacts`) | type |
| `Umpire.CheckModel.SavedSnapshot` (property `Snapshot`) | `Umpire.CheckModel.SavedFacts` (property `ProjectFacts`) | type |
| `Umpire.CheckModel.SnapshotProblem` | `Umpire.CheckModel.FactsProblem` | type |
| `Umpire.CheckModel.SnapshotSet` | `Umpire.CheckModel.FactsSet` | type |
| `Umpire.CheckModel.SnapshotText` | `Umpire.CheckModel.FactsText` | type |
| `Umpire.CheckModel.SnapshotCache` | `Umpire.CheckModel.FactsCache` | type |
| `Umpire.CheckModel.SnapshotTarget` | `Umpire.CheckModel.FactsTarget` | type |
| `Umpire.CheckModel.SnapshotScope` | `Umpire.CheckModel.FactsScope` | type |
| `Model.Infrastructure.DllSnapshots` | `Model.Infrastructure.DllProjectFacts` | type |
| `Blocks.Infrastructure.StateSnapshots` | `Blocks.Infrastructure.StateFacts` | type |
| `Umpire.CheckModel.Export.ArchitectureFile` | `Umpire.CheckModel.Export.DefinitionFile` | type |
| `AppModel.Snapshots` | `Architecture.Facts` | property |
| `CheckModelCommand.Architecture`, `ExportModelResult.Architecture`, `AppInput.Architecture` | `CheckModelCommand.Definition`, `ExportModelResult.Definition`, `AppInput.Definition` | property |
| `StateLayout.Architectures`, `Snapshots`, `ArchitectureFile`, `SnapshotFile`, `ArchitectureFileName`, `SnapshotFileName` | `StateLayout.Definitions`, `Facts`, `DefinitionFile`, `FactsFile`, `DefinitionFileName`, `FactsFileName` | member |
| `StateLayout.ArchitecturesFolder`, `SnapshotsFolder`, `ArchitectureExtension`, `SnapshotExtension` | `StateLayout.DefinitionsFolder`, `FactsFolder`, `DefinitionExtension`, `FactsExtension` | constant |
| `RootConfig.ArchitectureOf` | `RootConfig.DefinitionNameOf` | member |
| `DataCodes.NoSnapshot`, `DataCodes.OldSnapshot` | `DataCodes.NoFacts`, `DataCodes.OldFacts` (codes `UMP030802`, `UMP030803` stay) | constant |
| `BlocksCodes.BadArchitecture` | `BlocksCodes.BadDefinition` (code stays) | constant |
| `State/Architectures/` | `State/Definitions/` | folder |
| `<FullTypeName>.architecture.json` | `<FullTypeName>.definition.json` | file |
| `State/Snapshots/` | `State/Facts/` | folder |
| `<Assembly>.snapshot.json`, `<Assembly>.<tfm>.snapshot.json` | `<Assembly>.facts.json`, `<Assembly>.<tfm>.facts.json` | file |
| `UmpireSaveSnapshot` | `UmpireSaveFacts` | MSBuild property |
| `build/Umpire.Snapshot.targets` | `build/Umpire.Facts.targets` | file |
| `"path"` of a part row in the definition data | `"id"` | JSON field |
| `umpire.architecture = "Umpire.Vsa.Definition.VsaArchitecture, Umpire.Vsa"` | `umpire.architecture = "Umpire.Vsa.Definition.VsaDefinition, Umpire.Vsa"` | config value |
| `<AssemblyMetadata Include="Umpire.Architecture" Value="<Name>Architecture, <Assembly>" />` | `Value="<Name>Definition, <Assembly>"`: the key stays, a library that sets it changes the type name | assembly metadata |
| "The snapshot of X is old" | "The facts of X are old" | message |
| "The snapshot of X is not saved" | "The facts of X are not saved" | message |
| "No snapshot of X is saved" | "No facts of X are saved" | message |
| "<state>/Snapshots has no snapshot of the block X" | "<state>/Facts has no facts of the block X" | message |
| "State/ has no snapshot of the block X" | "State/ has no facts of the block X" | message |
| "... and its snapshot is in F. ... or remove the snapshot of the old project." | "... and its facts file is in F. ... or remove the facts file of the old project." | message |
| "the snapshot does not exist" | "the facts file does not exist" | message |
| "the architecture file has no sources" | "the definition file has no sources" | message |
| "no architecture of the block X is in State/Architectures" | "no definition of the block X is in State/Definitions" | message |
| "Inherit Architecture<TKernel> or the architecture of the pack." | "Inherit Definition<TKernel> or the definition of the pack." | message |
| "Add a class that inherits Architecture<TKernel> for this kernel" | "Add a class that inherits Definition<TKernel> for this kernel" | message |
| "The block architecture X has no public constructor with one Architecture parameter" | "The block definition X has no public constructor with one Definition parameter" | message |
| "X has no public constructor with one Architecture parameter." | "X has no public constructor with one Definition parameter." | message |
| "... and no architecture with a PDB loads from it." | "... and no definition with a facts file loads from it." | message |
| "does not name an architecture: the key umpire.architecture has no value" | "does not name a definition: the key umpire.architecture has no value" | message |
| "Name the architecture with its full type name and its assembly" | "Name the definition with its full type name and its assembly" | message |
| "a Block<TArchitecture> type" | "a Block<TDefinition> type" | message |
| "Only X, or an architecture that derives from it, can place Y." | "Only X, or a definition that derives from it, can place Y." | message |
| "Move the rule to the Rules of the architecture" | "Move the rule to the Rules of the definition" | message |
| "The architecture XArchitecture would inherit itself (CS0146)." | "The definition XDefinition would inherit itself (CS0146)." | message |
| "Adds a pack variant: a kernel that inherits VsaKernel, and an architecture for that kernel." | "Adds a pack variant: a kernel that inherits VsaKernel, and a definition for that kernel." | message |
| "X does not inherit Umpire.Architecture.Architecture" | "X does not inherit Umpire.Architecture.Definition" | message |
| "X is not an Architecture. Name an Architecture in OwnedBy or IOwnedBy<T>" | "X is not a Definition. Name a Definition in OwnedBy or IOwnedBy<T>" | message |
