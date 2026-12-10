namespace Umpire.CheckModel;

using System.Text.RegularExpressions;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Config;
using Umpire.IO;

// The input of one check of a block from State/. Projects, InnerBlocks and Definition are optional: the build job gives
// them from its earlier operations, and a check with no compile (--model true) finds them in State/. Libraries: library
// facts that a caller gives in memory (the tests).
public sealed record StateInput(string Block) {
    public ReportMode? Mode { get; init; }
    public IReadOnlyList<string>? Projects { get; init; }
    public IReadOnlyList<string>? InnerBlocks { get; init; }
    public IReadOnlyList<string>? IgnoredFolders { get; init; }
    public string? Definition { get; init; }
    public IReadOnlyList<ProjectFacts> Libraries { get; init; } = [];
    public string? Target { get; init; }
    public CurrentProject? Current { get; init; }
    public string? Bin { get; init; }
    public IReadOnlyList<string> Definitions { get; init; } = [];
    public string? Selected { get; init; }
    public CheckConfig? Config { get; init; }

}

// The check model of one block, made at each run from State/ and .umpireconfig. No block file and no definition file.
public static class StateModel {
    const string ExternalRoot = "/_/externals/";
    static readonly Regex SeverityKey =
        new(@"^umpire\.(?<code>UMP\d+)\.severity$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // The architecture of a block: selection (a), the kernel of the app entry in the facts of its projects (selection (b)),
    // umpire.architecture of the block config, and the architecture that the job loaded (the first build, before the analyzer
    // can read the definition file).
    public static string? DefinitionNameOf(StateFiles state, string block, IReadOnlyList<SavedFacts> own, string? loaded) =>
        state.ByDefinitionFolder(block)
        ?? state.ByKernel(AppKernels.Of(own.Select(s => s.ProjectFacts), state.Facts.Select(s => s.ProjectFacts)))
        ?? Configured(block)
        ?? loaded;

    // The facts files of the block, with no facts file of its definition project.
    public static IReadOnlyList<SavedFacts> OwnOf(
        StateFiles state, string block, IReadOnlyList<string>? projects = null, IReadOnlyList<string>? ignoredFolders = null) =>
        OwnOf(state, block, projects, projects is null ? null : RootConfig.IgnoredIn(block, ignoredFolders ?? []));

    public static IReadOnlyList<SavedFacts> UsedBy(StateFiles state, string block) {
        var byProject = state.Facts.ToLookup(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase);
        var used = new List<SavedFacts>(state.FactsOf(block));
        var names = new HashSet<string>(used.Select(s => s.ProjectFacts.Project), StringComparer.OrdinalIgnoreCase);
        var next = new Queue<SavedFacts>(used);
        while (next.Count > 0) {
            var references = next.Dequeue().ProjectFacts.References.Where(reference => names.Add(reference.Name));
            foreach (var reference in references) {
                foreach (var other in byProject[reference.Name]) {
                    used.Add(other);
                    next.Enqueue(other);
                }
            }
        }
        return used;
    }

    static IReadOnlyList<SavedFacts> OwnOf(StateFiles state, string block, IReadOnlyList<string>? projects, IgnoredFolders? ignored) {
        var definition = state.DefinitionOf(block);
        var own = state.FactsOf(block).Where(s => !ReferenceEquals(s, definition));
        return projects is null || ignored is null
            ? [.. own]
            : [.. own.Where(s => projects.Contains(s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase)
                || IsInnerDefinition(s, block, ignored))];
    }

    static bool IsInnerDefinition(SavedFacts saved, string block, IgnoredFolders ignored) {
        var folder = BlockPath.Full(saved.ProjectFacts.Folder ?? saved.Loaded.Root);
        return DefinitionType.BlockFolder(Path.Combine(folder, DefinitionType.FolderName)) is { } owner && BlockPath.IsUnder(block, owner)
            && !DefinitionFolder.IsSkippedFolder(block, folder, ignored);
    }

    public static CheckInput Load(StateFiles state, StateInput input) {
        var block = BlockPath.Full(input.Block);
        var config = Config(input, block, state);
        var own = OwnOf(state, block, input.Projects, RootConfig.IgnoredIn(block, config.IgnoredFolders));
        var name = (input.Selected is { } selected && state.Definition(selected) is not null ? selected : null)
            ?? DefinitionNameOf(state, block, own, input.Definition)
            ?? throw new InvalidOperationException(
                $"no definition of the block {block} is in {state.Layout.Definitions}. Build the block, or set {RootConfig.ArchitectureKey}");
        var architecture = state.Definition(name)
            ?? throw new InvalidOperationException($"{state.Layout.DefinitionFile(name)} does not exist. Build the block again");
        var problems = new List<FactsProblem>(state.Problems);
        var current = input.Current?.ProjectFacts;
        var loadedOwn = new List<LoadedFacts>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (current is not null) {
            names.Add(current.Project);
            loadedOwn.Add(LoadedFacts.Of(block, current));
        }
        foreach (var project in own.GroupBy(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase).Where(g => names.Add(g.Key))) {
            loadedOwn.Add(OfTarget(project, input.Target).Loaded);
        }
        foreach (var missing in (input.Projects ?? []).Where(names.Add)) {
            problems.Add(new FactsProblem(missing, state.Layout.FactsFile(missing, null, null), "the facts file does not exist"));
        }
        var others = Others(state, block, loadedOwn, names, input.Target);
        var libraries = input.Libraries.Where(l => names.Add(l.Project)).Select(l => LoadedFacts.Of(block, l)).ToList();
        libraries.AddRange(Libraries(state, block, [.. loadedOwn, .. others], names, input));
        var facts = new List<LoadedFacts>([.. loadedOwn, .. others, .. libraries]);
        var used = new HashSet<string>(
            UsedBy(state, block).Select(s => s.ProjectFacts.Project), StringComparer.OrdinalIgnoreCase);
        var rest = RestOf(state, names, input.Target)
            .Where(s => used.Contains(s.ProjectFacts.Project)).ToList();
        facts.AddRange(rest);
        var loadedProjects = new HashSet<string>(loadedOwn.Concat(others).Select(s => s.ProjectFacts.Project), StringComparer.OrdinalIgnoreCase);
        var shadowed = RestOf(state, loadedProjects, input.Target).Where(s => names.Contains(s.ProjectFacts.Project));
        var merged = TypeMerge.Of([.. loadedOwn, .. others, .. shadowed, .. libraries, .. rest], architecture.Data, loaded => SourceOf(loaded, state));
        var chains = new MergedChains(merged.Types, assembly => LibraryNextTo(input, block, assembly), state.Bridge);
        var noFacts = Parts.NoFacts(architecture.Data, chains);
        problems.AddRange(noFacts.Select(concept => new FactsProblem(
            concept.Assembly, architecture.File, $"no facts of concept {concept.FullName}, so the concept matches only itself.", IsLibrary: true)));
        var inputs = new Inputs(
            new Sources(DefinitionSources(state, block, architecture)), config, architecture.Data, facts);
        var set = new FactsSet(current, loadedOwn, others, libraries, problems);
        var model = Architecture.Of(inputs, block, chains);
        var trust = new Trust(model, set, merged.Conflicts, DiskState.Instance) {
            NoFacts = noFacts,
            SkippedDefinitions = state.SkippedDefinitions,
        };
        return new CheckInput(model, trust, DiskState.Instance);
    }

    public static CheckConfig Config(StateInput input, string block, StateFiles state) {
        if (input.Config is { } given) {
            return given with {
                Mode = input.Mode ?? given.Mode,
                InnerBlocks = input.InnerBlocks is { } blocks ? [.. blocks.Select(folder => PathText.SlashOf(block, folder))] : given.InnerBlocks,
                IgnoredFolders = input.IgnoredFolders ?? given.IgnoredFolders,
            };
        }
        var config = UmpireConfig.Find(block);
        var inner = input.InnerBlocks ?? InnerOf(state, block);
        return new CheckConfig(
            input.Mode ?? ReportModes.Of(CheckOptions.Of(config).Mode),
            Severities(config.Values()),
            [.. FolderAliasConfig.Of(config, block).Aliases.Select(alias => new FolderAlias(alias.Folder, alias.As))],
            input.IgnoredFolders ?? CheckOptions.Of(config).IgnoredFolderList,
            [.. inner.Select(folder => PathText.SlashOf(block, folder))],
            [.. Inputs(config, block)]) {
            Artifacts = RootConfig.Find(block)?.Artifacts ?? IgnoredFolders.DefaultArtifacts,
        };
    }

    public static Dictionary<string, string> Severities(IEnumerable<KeyValuePair<string, string>> config) {
        var severities = new Dictionary<string, string>();
        foreach (var pair in config) {
            if (SeverityKey.Match(pair.Key) is { Success: true } key) {
                severities[key.Groups["code"].Value.ToUpperInvariant()] = pair.Value;
            }
        }
        return severities;
    }

    static string? Configured(string block) {
        try {
            return RootConfig.DefinitionNameOf(UmpireConfig.Find(block));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return null;
        }
    }

    static List<LoadedFacts> RestOf(StateFiles state, HashSet<string> loaded, string? target) => [.. state.Facts
        .Where(s => !loaded.Contains(s.ProjectFacts.Project)).GroupBy(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase)
        .Select(project => OfTarget(project, target).Loaded)];

    static string SourceOf(LoadedFacts loaded, StateFiles state) =>
        state.Facts.FirstOrDefault(s => ReferenceEquals(s.ProjectFacts, loaded.ProjectFacts)) is { } saved ? $"{loaded.ProjectFacts.Project} ({saved.File})"
        : loaded.ProjectFacts.Source is { Path.Length: > 0 } mark ? $"{loaded.ProjectFacts.Project} ({mark.Path})"
        : loaded.ProjectFacts.Project;

    static SavedFacts OfTarget(IEnumerable<SavedFacts> project, string? target) {
        var all = project.ToList();
        return all.FirstOrDefault(s => target is not null && string.Equals(s.ProjectFacts.Target, target, StringComparison.OrdinalIgnoreCase))
            ?? all[0];
    }

    // The inner blocks with no value from the job: the blocks of other facts files under this block.
    static IReadOnlyList<string> InnerOf(StateFiles state, string block) => [.. state.Facts.Select(state.BlockOf)
        .Where(folder => !PathText.Equal(BlockPath.Full(folder), block) && BlockPath.IsUnder(block, folder))
        .Distinct(PathText.Comparer)];

    // The facts files of other blocks that the own projects reference, also through other references.
    static List<LoadedFacts> Others(
        StateFiles state, string block, IReadOnlyList<LoadedFacts> own, HashSet<string> names, string? target) {
        var byProject = state.Facts.Where(s => !PathText.Equal(state.BlockOf(s), block))
            .GroupBy(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => OfTarget(g, target), StringComparer.OrdinalIgnoreCase);
        var others = new List<LoadedFacts>();
        var next = new Queue<LoadedFacts>(own);
        while (next.Count > 0) {
            foreach (var reference in next.Dequeue().ProjectFacts.References) {
                if (byProject.TryGetValue(reference.Name, out var other) && names.Add(reference.Name)) {
                    others.Add(other.Loaded);
                    next.Enqueue(other.Loaded);
                }
            }
        }
        return others;
    }

    // The facts of the other external assemblies: the facts file next to the DLL, else the externals of the facts.
    static List<LoadedFacts> Libraries(
        StateFiles state, string block, IReadOnlyList<LoadedFacts> loaded, HashSet<string> names, StateInput input) {
        var libraries = new List<LoadedFacts>();
        var externals = loaded.SelectMany(s => s.ProjectFacts.Externals.Select(t => new SourcedRow(t, s.ProjectFacts)))
            .GroupBy(t => t.Row.Ref.Assembly, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.GroupBy(t => t.Row.Ref).Select(t => t.First()).ToList(), StringComparer.OrdinalIgnoreCase);
        var assemblies = new Queue<string>(loaded.SelectMany(s => s.ProjectFacts.References.Select(r => r.Name)).Concat(externals.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.Ordinal));
        while (assemblies.Count > 0) {
            var assembly = assemblies.Dequeue();
            if (!names.Add(assembly)) {
                continue;
            }
            if (NextToDll(input, assembly) is { } local && ReadLibrary(block, local) is { } facts) {
                libraries.Add(LoadedFacts.Of(block, facts));
                foreach (var reference in facts.References.Select(r => r.Name).Where(name => !names.Contains(name))) {
                    assemblies.Enqueue(reference);
                }
                continue;
            }
            if (externals.TryGetValue(assembly, out var types)) {
                var path = ExternalRoot + assembly + ".cs";
                var placed = types.Select(t => t.Row with { Local = true, Paths = [path] }).ToList();
                libraries.Add(LoadedFacts.Of(block, ProjectFacts.Of(assembly, [new FileFacts(path, false)], [.. placed, .. ChainRows(types, placed)]) with {
                    Source = DiskFiles.Mark(block, state.Folder),
                }));
            }
        }
        return libraries;
    }

    static IReadOnlyList<FileMark> DefinitionSources(StateFiles state, string block, SavedDefinition architecture) {
        if (state.DefinitionOf(block) is not { } definition) {
            return [DiskFiles.Mark(block, architecture.File)];
        }
        var written = File.GetLastWriteTimeUtc(definition.File);
        var files = definition.ProjectFacts.Files.Where(f => !f.IsGenerated).Select(definition.Loaded.FileOf)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var sources = files
            .Select(file => File.GetLastWriteTimeUtc(file) > written ? Old(block, file) : DiskFiles.Mark(block, file))
            .OrderBy(mark => mark.Path, StringComparer.Ordinal);
        var project = definition.ProjectFacts.ProjectFile is { Length: > 0 } file ? [state.FullPath(file)] : Array.Empty<string>();
        var changed = files.Concat(project).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
        return changed > File.GetLastWriteTimeUtc(architecture.File) ? [.. sources, Old(block, architecture.File)] : [.. sources];
    }

    static FileMark Old(string block, string file) => DiskFiles.Mark(block, file) with { Hash = FileMark.Unknown, Modified = 0 };

    static ProjectFacts? LibraryNextTo(StateInput input, string block, string assembly) =>
        NextToDll(input, assembly) is { } file ? ReadLibrary(block, file) : null;

    public static ProjectFacts? ReadLibrary(string block, string file) {
        try {
            return FactsCache.Read(file) with { Source = DiskFiles.Mark(block, file) };
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    static string? NextToDll(StateInput input, string assembly) {
        if (input.Bin is not { Length: > 0 } bin) {
            return null;
        }
        var name = assembly + StateLayout.FactsExtension;
        return new[] { Path.Combine(bin, name) }.Concat(input.Definitions.Select(DefinitionDlls.FactsOf))
            .FirstOrDefault(file => File.Exists(file) && Path.GetFileName(file).Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    static IEnumerable<FileMark> Inputs(UmpireConfig config, string block) =>
        (config.FilePath is { } file ? new[] { file } : [])
            .Concat(SourceFiles.ProjectFiles(block)).Concat(SourceFiles.ConfigFiles(block))
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(file => DiskFiles.Mark(block, file));

    static IEnumerable<FactsEntry> ChainRows(IReadOnlyList<SourcedRow> types, IReadOnlyList<FactsEntry> placed) {
        var known = new HashSet<Umpire.Architecture.TypeRef>(placed.Select(t => t.Ref));
        var lineages = new Dictionary<ProjectFacts, Umpire.Architecture.Lineage>();
        foreach (var type in types) {
            if (!lineages.TryGetValue(type.Source, out var lineage)) {
                lineages[type.Source] = lineage = new Umpire.Architecture.Lineage(type.Source.Types.Select(t => t.Type));
            }
            var chain = new HashSet<Umpire.Architecture.TypeRef>(lineage.Of(type.Row.Type));
            chain.ExceptWith(type.Source.Externals.Select(t => t.Ref));
            foreach (var row in type.Source.Types.Where(t => chain.Contains(t.Ref) && known.Add(t.Ref))) {
                yield return row with { Local = false, Paths = [] };
            }
        }
    }

    sealed record SourcedRow(FactsEntry Row, ProjectFacts Source);
}
