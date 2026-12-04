# T3 findings

The T3 build changes the shape of the Umpire state files. This list gives each break that the build caused or exposed, how the build disabled it, and what a fix needs. Later sessions fix the breaks from this list.

The design source is the page "State File Shapes" (Agreed tab and Final review list).

## Overview

| ID | Area | PR | State |
|---|---|---|---|
| F1 | Facts top fields for T1 | 1 | Kept, remove in T1 |
| F2 | Base chains in one facts file | 1 | Design change |
| F3 | Lines of findings | 1 | Text search, 2 tests ignored |
| F4 | Files of uses | 1 | 1 test ignored |
| F5 | Member names | 1 | 17 tests ignored |
| F6 | Generated files | 1 | Test changed |
| F7 | Freshness of library facts | 1 | Trusted, fix in T5 |
| F8 | Architecture selection by kernel | 1 | App kernel only |
| F9 | Old facts and surfaces | 1 | Tests removed |
| F10 | Findings that old data hid | 1 | 1 rule disabled, 1 rule added |
| F11 | Kinds of uses | 1 | All read as Type |
| F12 | Type place rules | 2 | Export writes none, 12 tests ignored |
| F13 | Text of a match finding | 2 | Text changed, 1 test changed |
| F14 | Settings part of a module | 2 | Rule added, baseline changed |
| F15 | Two kinds of TakenBy | 2 | Kept, decide in the Architecture |
| F16 | Old architecture files in State | 2 | Delete the files |
| F17 | Rules of a base concept | 2 | Text names the base concept |
| F18 | Counts of `HasTypes<object>` | 2 | Taken types are counted |
| F19 | Gaps of TakenBy and InSame | 2 | Recorded, no test |
| F20 | Option level `.umpireconfig` | 3 | Not read |
| F21 | Concepts with no facts | 3 | Finding, concept matches only itself |
| F22 | Compile check with no concept facts | 3 | Analyzer skips the block |
| F23 | Matches on the part rows | 3 | Design change |
| F24 | Order of the rules | 3 | Uses, counts, traits |
| F25 | Definition sources | 3 | Facts of the definition project, 1 test ignored |
| F26 | Old architecture files | 3 | Not read |
| F27 | Resolved definition in tests | 3 | Tests write version 3 |
| F28 | Gaps of the parity oracle | 3 | Recorded, no test |
| F29 | Group key of a match | 3 | Recorded, short names differ |
| F30 | Concept options from the first part | 3 | Recorded |
| F31 | Scope filters in the file | 3 | Recorded |
| F32 | Missing nullable fields | 3 | Accepted in all records |
| F33 | Hashes of the definition files | 3 | Hash not used |

## F1: facts top fields for T1

- **Break:** the v5 facts file keeps the top fields `project`, `root`, `block`, `projectFile`, `target` and `notCompiled`, and adds `filesWithNoType`. The design has only `version` and `types`.
- **Cause:** T1 code reads them: `StateSnapshots` (regex on `block` and `root`), `StateFiles`, `SnapshotTarget`, `SourceFiles.HasNew`.
- **Disabled:** none. The fields stay as they were.
- **`filesWithNoType`:** the compiled source files with no type, for example `global using` files and `AssemblyInfo.cs`. Without them, `SourceFiles.HasNew` finds a "new" file at each run, and the check marks all facts as old.
- **Fix needs:** T1 computes the block and the root on read, and finds the project file and the target from the file name. Then remove the six fields from `FactsDocument`. Keep a list of the compiled files, or let the check compare the files of the project with the paths of its types and `filesWithNoType`.

## F2: base chains in one facts file

- **Break:** two relations differ from the agreed shape.
  - `implements` lists all interfaces of a type, also the inherited interfaces.
  - The `args` of the `base` relation also hold the type arguments of the deeper base types.
- **Cause:** the engine reads the full base chain and all interfaces of a type (`TypeContent.Bases`, `AllInterfaces`, `BaseArguments`). An outside entry has no interface list. So one facts file must give the full chain.
- **Disabled:** none. An outside entry in the base chain of a local type gets a `base` relation to the next type of that chain.
- **Effects on the rules after a read:**
  - A nested type argument is not in `args`. For `Api : Base<List<InternalDto>>`, the exposure check does not see `InternalDto` (false negative).
  - The type arguments of a deeper base go to the direct `base` relation. For `A : B` and `B : Deep<Hidden>`, the exposure check gives A a "base type" exposure of `Hidden` (false positive).
  - The position of an argument in `TypeShape.Types` can differ from the old position.
- **Fix needs:** the Architecture (PR 4) merges the types of all facts files. Then `implements` can hold only the direct interfaces, and the chain comes from the merged types.

## F3: lines of findings

- **Break:** the facts have no line and no column (K11). A finding of the check (CLI) had the line of the fact.
- **Cause:** K11.
- **Disabled:** `Rules.PositionOf` searches the source file when the check reports a finding. A type finding gets the line of the type declaration. A use finding gets the first line with the name of the used type, after the declaration. For DLL facts, the test expectations use the declaration line, not the first sequence point. The analyzer of the compile still has exact lines.
- **Ignored tests:** `RuleTests.A_use_that_no_rule_allows_is_a_finding_at_the_line_of_the_use`, `ModelJobTests.A_finding_is_a_line_with_the_file_the_line_and_the_code`. They have no source file on disk.
- **Fix needs:** a decision about the position of a use finding (text search, or a line in the facts as a detail).

## F4: files of uses

- **Break:** a relation has no file. All uses of a partial type are in its first path.
- **Ignored test:** `AppModelTests.A_partial_type_is_one_type_with_the_facts_of_each_file`.
- **Fix needs:** the Architecture binds each path of a partial type (the partial types item of the design). A use finding then needs a file search (see F3).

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
- **Fix needs:** the tag details item of the design (a tag holds details, for example the members of `mutable`), and a member name on `expose` if the findings must name the member.

## F6: generated files

- **Break:** `paths` holds only the written source files. A type in only generated files has no path, so the check reads it as unplaced. A generated part of a partial type is not a file of the type.
- **Changed test:** `GeneratedFileTests.A_partial_type_with_a_generated_part_is_in_the_folder_of_its_written_file` expects one file.
- **Fix needs:** none, if the design stays. The writer does not write the uses of generated files and the compiler-made members.

## F7: freshness of library facts

- **Break:** the facts file has no `source` mark. The check cannot see if a library facts file is older than its DLL.
- **Disabled:** a library with no source mark is current (`Freshness.IsCurrent`). The engine still marks the shipped library files on read.
- **Fix needs:** T5 (package files): the place of the facts of a DLL, and its freshness rule.

## F8: architecture selection by kernel

- **Break:** the facts file has no `architecture` field (K14). The check selects the architecture by the Definition/ folder, then by the kernel chain of the app class, then by `umpire.architecture`.
- **Cause:** the kernel chain comes from the facts (`AppKernels`): the type argument of `IAppEntry<T>` and its base chain. A kernel base outside all loaded facts is not in the chain.
- **Disabled:** none.
- **Fix needs:** the Architecture (PR 4) merges the library facts of the definition assemblies. Then the chain is complete.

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

- **Disabled rule:** `src/framework/Kernel/Definition/Pack.cs` had `protected override void Rules(RuleBook rules) => rules.For<Pack>().HasTypes<Architecture>().AtLeast(1);`. The rule finds 0 types of Architecture in `src/tooling/Templates/App/Packs/SamplePack`, but `SamplePackArchitecture` is in its `Definition/` project.
- **Fix needs:** find why the count of the Pack instance does not see the types of the pack `Definition/` project, then restore the rule.

## F11: kinds of uses

- **Break:** a `use` relation has no kind. The reader gives each use the kind `Type`, and no `TargetMember`.
- **Disabled:** none. No rule reads the kind of a use today.
- **Fix needs:** a kind on `use` only if a rule needs it.

## F12: type place rules

- **Break:** the export writes no place rule. `Definition.Places` is empty, and `ResolvedArchitecture.Places` gets no statement. The engine check `ReferenceCheck.TypePlaces` (`UMP020304`) and the framework check `ContentCheck.Places` find nothing.
- **Cause:** the type place rules item of the T3 design.
- **Disabled:** `DefinitionExport` writes `[]` for `Places`. `ResolvedArchitecture` gives `[]` to `ContentCheck.Places`. The API `rules.Type<T>().OnlyIn<S>()` stays, and the compiler still validates each place rule.
- **Ignored tests:**
  - `ContentPlaceTests.A_derived_attribute_is_an_owned_attribute`.
  - `ContentTests`: `An_attribute_in_another_part_fails`, `A_type_with_two_places_can_be_in_each_of_them`, `Two_place_rules_of_one_type_join_their_places`, `A_use_of_a_type_in_another_part_fails`, `A_base_class_is_a_use`, `The_type_itself_is_not_a_use`, `A_place_rule_of_a_concept_keeps_the_places_under_the_concept`, `The_place_check_reads_a_nested_type`, `A_generic_attribute_matches_its_closed_form`. Three of them expect no finding. They pass with no rule, so they test nothing.
  - `BadAppTests`: `An_attribute_on_a_member_of_another_part_gives_UMP020304`, `A_use_of_an_external_type_in_a_lambda_outside_its_places_gives_UMP020304`.
- **Changed test:** `DefinitionExportTests.Each_statement_of_the_data_has_the_text_of_the_definition` expects an empty `Places` list.
- **Not ignored:** `ContentTests.A_place_rule_of_a_concept_refuses_a_place_outside_the_concept` (the compiler still refuses the rule). `ContentFactsTests` has a place rule, but no test of it fails.
- **Fix needs:** the design of the type place rules item. Then restore the export (`DefinitionExport.Place`, in the history of this PR) and the input of `ContentCheck.Places`.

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
- **Disabled:** none. `VsaArchitecture` has three rules for the settings part:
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
- **Fix needs:** the Architecture (PR 4) decides one meaning for the binding filters `Takes` and `TakenBy`.

## F16: old architecture files in State

- **Break:** the build stops with `UMP030801`: an old `State/Architectures/*.architecture.json` has the field `bodyFolder`, but `PartDefinition` does not have it.
- **Cause:** `PartDefinition` has no `BodyFolder` and has the field `TakenBy`. The check reads all architecture files of the state folder before the build writes them again. The format number of the definition (2) stays.
- **Disabled:** none. Delete the `State/Architectures` folders of a local clone one time.
- **Fix needs:** the reader rewrites or ignores an architecture file of an old shape, or the format number changes with each shape change.

## F17: rules of a base concept

- **Break:** the compiler calls the `Rules` of each declaring level one time. `Module.Rules` runs one time with the scope `Module`, not one time for each kind (`Feature`, `Plugin`). The text of its rules names `Module`, for example "Module(Self) has types of Module exactly 1", not "Module(Self) Under<Feature> ...".
- **Cause:** item 4 of the plan.
- **Disabled:** none. The subjects of the rule are all parts of the kinds of `Module`, so the export gives each part its rule, and the findings stay. Only the rule text changed.
- **Ignored tests:** none.
- **Fix needs:** the Architecture (PR 4) resolves an entry of a base concept to its kinds.

## F18: counts of `HasTypes<object>`

- **Break:** the compiler has no `SkipTaken`. Each `HasTypes<object>()` count also counts a type that another type of the set takes as a type argument. Examples: `EveryFormArchitecture` `For<Slice>().HasTypes<object>().AtMost(9)`, the Shop test `For<App>(Depth.Self).HasTypes<object>().AtLeast(9)`.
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
- **Fix needs:** the Architecture (PR 4) binds by the merged facts. Then use only the base class arguments for the filter, refuse an `InSame` with no match before it, and report a filter on a part with its own folder.
## F20: option level `.umpireconfig`

- **Break:** the reader resolves each option on the ladder rule entry, part, concept, architecture, `PartOptions.BuiltIn`. `.umpireconfig` is not a level.
- **Cause:** no config key sets an option of a part.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** add the level `.umpireconfig` to the ladder (between the architecture and `BuiltIn`) when a config key sets an option.

## F21: concepts with no facts

- **Break:** the reader gets the base types of a concept from `IConceptChains`. With no chain, the concept matches only itself, so a rule of its base concept does not apply to its parts.
- **Cause:** the facts of a definition project have the base chain of its local types only (F2). The facts of `Umpire.Architecture`, `Umpire.Kernels.Definition` and the VSA definition exist only as the library facts of the package. In this repository (source mode), no State folder has them.
- **Disabled:** the check reads the chains in this order: the facts files in `State/Snapshots/`, the library facts that the engine ships, then the definition that the build job loaded (`TypeChains`, through `ExportModelResult.Chains` and `CheckModelCommand.Chains`) or the compilation of the analyzer (`IModelFacts.BasesOf`). A concept with no chain gives `UMP030802` "no facts of concept X" (`SnapshotProblem` with `IsLibrary`).
- **Ignored tests:** none. `DefinitionExportTests.A_concept_with_no_facts_is_a_finding_and_matches_only_itself` tests the behavior.
- **Fix needs:** the Architecture (PR 4) reads the chains from the merged library facts and removes the bridge (the chains of the loaded definition and of the analyzer compilation), or a facts file of the definition project holds the base chain of each concept that it names or places.

## F22: compile check with no concept facts

- **Break:** the analyzer does not check the types of a project if a concept of its architecture has no chain. It gives `UMP030807` (info), and the build job checks the types. Example: `Umpire.Cli` in this repository, because its compilation does not reference the definition assemblies.
- **Cause:** F21. With wrong chains, the compile gave false `UMP020101` errors, for example "Host uses Plugin" (Plugin is a kind of Module).
- **Disabled:** `ModelRun.Load` returns no app model when `SavedArchitecture.NoFacts` is not empty.
- **Ignored tests:** none.
- **Fix needs:** F21. PR 4 removes the bridge of F21, and the analyzer then checks each project again.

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

- **Break:** the file has no `sources`. The definition sources of the check (`BlockSettings.DefinitionSources`) are the files of the facts file of the definition project (all its files in `<block>/Definition/`). A file that is newer than the facts file has an unknown hash, so it is old. If the facts file is newer than the architecture file, the architecture file has an old mark too: the analyzer touches the facts file at each compile of the definition, and the architecture file is from an earlier build. `ArchitectureFile.Write` touches a file with the same text, so a build job makes the file current again. With no definition project, the mark is the architecture file, which is always current. Thus the text "the architecture file has no sources" does not occur.
- **Cause:** the design removes `sources`.
- **Disabled:** selection (a) (`StateFiles.ByDefinitionFolder`) selects the architecture whose type is a local type of the definition facts, else the architecture that names a local type (a pack, for example `PackArchitecture` with the kernel concepts of the pack).
- **Ignored tests:** `TrustTests.A_block_file_with_no_mark_of_the_definition_gives_warnings`.
- **Changed tests:** `TrustTests.An_old_definition_file_gives_warnings` sets the write time of the definition file explicitly, before and after the facts file. `SampleState` writes the facts file first, then the architecture file one second later.
- **Fix needs:** a decision if a definition from a package needs a mark (the old mark was the definition DLL).

## F26: old architecture files

- **Break:** the reader does not read an architecture file of another version (`DefinitionData.IsCurrent`). The block has no architecture until the next build writes the file again. This fixes F16.
- **Cause:** the files of version 2 in `State/Architectures` of a local clone.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** none.

## F27: resolved definition in tests

- **Break:** the hand-built resolved definitions of the tests (`Samples.Layers` and the definitions of `FreshDataTests`, `TrustTests`, `ReferenceTrustTests`, `ModelJobTests`) are not a file. The `StateFolder` file `definition.json` keeps the resolved form (format 2). Only tests use it.
- **Cause:** version 3 holds the definition as the code wrote it, not the resolved form.
- **Disabled:** `SampleData` (tests) writes a resolved definition as version 3: full options on each part, the use rules, counts, matches and traits from their entries, and the required counts as `requiredType`. `SampleState` writes the file and a facts file of the definition project with the concepts. `Samples.Layers` is the resolution of `Samples.LayersData`. `FixtureApps`, `ModelRules` and the parity runs use `TypeChains.Resolve` (write version 3, read version 3).
- **Ignored tests:** none.
- **Fix needs:** the Architecture (PR 4) replaces the resolved form and `StateFolder`.

## F28: gaps of the parity oracle

- **Break:** the parity tests compare some parts of the resolved definition only as text or as a count. These are the count subjects, the counted parts, the groups of the required counts, the match subjects, the taken parts, the group parts of a match, the trait subjects, the part position of a `NameRule` and `IsApp`. A wrong part with the same text or the same count is not found.
- **Cause:** the oracle compares the old export and `DataResolve` by text where the two use different part objects.
- **Disabled:** none.
- **Ignored tests:** none. No test compares `FactsConceptChains` or `CompileChains` with `TypeChains` on a real definition.
- **Fix needs:** a compare by part path for each field above, and one chain test on a fixture definition.

## F29: group key of a match

- **Break:** `DataResolve` groups the matches by the full `TypeName` of the concept. The `Compiler` groups them by `Match.ToString()`, which has short names. Two concepts with one short name are one group in the `Compiler` and two groups in `DataResolve`.
- **Cause:** the port uses the full name, the old code uses the text.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** one key in the two places. The full name is the correct key.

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
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a decision if the facts records need a strict read.

## F33: hashes of the definition files

- **Break:** `DiskFiles.Mark` makes the hash of each definition source file at each run. The check does not read this hash. A source that is newer than the facts file gets an unknown hash. Each other source has the write time of the same run, so `IsCurrent` stops at the write time.
- **Cause:** `DefinitionSources` uses the general mark of a file.
- **Disabled:** none.
- **Ignored tests:** none.
- **Fix needs:** a mark with the write time only, if the hash time is a problem on a large definition.
