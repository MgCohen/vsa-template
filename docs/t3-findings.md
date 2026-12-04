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
