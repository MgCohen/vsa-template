namespace Umpire.CheckModel;

using System.Collections.Concurrent;

public sealed class Architecture {
    readonly ConcurrentDictionary<object, Lazy<object>> once = new();
    readonly Dictionary<string, AppType> byName = new(StringComparer.Ordinal);
    readonly Dictionary<TypeName, AppType> byType = [];
    readonly HelperPlaces helpers;
    readonly Places places;
    readonly FolderPaths paths;
    readonly HashSet<string> pathless;
    readonly bool ignoresUnknown;

    internal Architecture(
        Inputs inputs, MergedFacts merged, DataResolution resolution, string block, FactsSet facts,
        CurrentProject? current, IFileState files) {
        Inputs = inputs;
        MergedTypes = merged.Types;
        BaseConflicts = merged.Conflicts;
        (Definition, Bases) = (resolution.Definition, resolution.Bases);
        NoFacts = resolution.NoFacts;
        Files = files;
        Block = block;
        var config = inputs.Config;
        Parts = Part.All(Definition);
        Facts = facts.Own;
        Problems = facts.Problems;
        InnerBlocks = [.. config.InnerBlocks.Select(folder => BlockPath.In(block, folder))];
        paths = new FolderPaths(block, [.. Definition.FolderAliases, .. config.FolderAliases], config.IgnoredFolders);
        places = new Places(Parts, paths, InnerBlocks);
        Known = [.. facts.All.SelectMany(facts => TypesOf(facts, current))];
        pathless = new HashSet<string>(facts.Pathless, StringComparer.OrdinalIgnoreCase);
        ignoresUnknown = facts.IgnoresUnknown;
        places.ReadTakers(Known);
        foreach (var type in Known) {
            places.Place(type);
            if (ignoresUnknown && pathless.Contains(type.Project)) {
                type.Placement = null;
            }
            byType[type.Name] = type;
            if (!byName.ContainsKey(type.Name.FullName)) {
                byName.Add(type.Name.FullName, type);
            }
        }
        helpers = new HelperPlaces(Known);
        Saved = facts.Saved;
        Loaded = facts.All;
        HasOthers = facts.Own.Count > 1 || facts.All.Count > facts.Own.Count + facts.Libraries.Count;
        Types = [.. Known.Where(t => t.IsUnmapped || t.Placement is { IsExternal: false })];
        Map = new Map(Bindings(), name => byType.TryGetValue(name, out var type) ? helpers.Of(type) : null);
        Trust = new Trust(this, facts, helpers);
    }

    public Inputs Inputs { get; }
    public IReadOnlyList<MergedType> MergedTypes { get; }
    public IReadOnlyList<BaseConflict> BaseConflicts { get; }
    public Map Map { get; }
    public Definition Definition { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Bases { get; }
    public IReadOnlyList<TypeName> NoFacts { get; }
    public bool HasOthers { get; }
    public string Block { get; }
    public IReadOnlyList<Part> Parts { get; }
    public IReadOnlyList<LoadedFacts> Facts { get; }
    public IReadOnlyList<FactsProblem> Problems { get; }
    public IReadOnlyList<string> InnerBlocks { get; }
    public IReadOnlyList<AppType> Types { get; }
    public Trust Trust { get; }
    public IFileState Files { get; }
    public IReadOnlyList<LoadedFacts> Saved { get; }
    public IReadOnlyList<LoadedFacts> Loaded { get; }

    public Selector Selector => Once(nameof(Selector), () => new Selector(Inputs.Definition, Parts, Bases, Map));

    public IReadOnlyList<LoadedRule> Rules => Once(nameof(Rules), () => Selector.Rules());

    public IReadOnlyList<LoadedRule> Matches => Once(nameof(Matches), () => Selector.Matches());

    public Decisions Decisions => Once(nameof(Decisions), () =>
        new Decisions(Selector, Parts, [.. Rules.Where(rule => rule.Verb is UseVerb).Select(rule => rule.As<UseVerb>())]));

    IReadOnlyList<AppType> Known { get; }

    public IReadOnlyList<AppType> TypesOf(string project) => [.. Types.Where(t => t.Project == project)];

    public AppType? Find(TypeName name) =>
        byType.TryGetValue(name, out var exact) ? exact : byName.TryGetValue(name.FullName, out var named) ? named : null;

    public Placement? PlacementOf(AppType type) => helpers.Of(type);

    public Target? TargetOf(TypeName name) {
        if (Find(name) is { } type) {
            return PlacementOf(type) is { } placement ? new Target(name, placement, type) : null;
        }
        return !ignoresUnknown && places.Outside(name) is { } outside ? new Target(name, outside, null) : null;
    }

    public Decision DecisionFor(Placement from, Placement to) => Decisions.Of(from.Part, from.Values, to.Part, to.Values);

    internal bool IsIgnored(string file) => paths.IsIgnored(file);

    internal T Once<T>(object key, Func<T> make) where T : class =>
        (T)once.GetOrAdd(key, _ => new Lazy<object>(make)).Value;

    List<TypeBinding> Bindings() {
        var bindings = new List<TypeBinding>();
        foreach (var type in Known.Where(t => t.Placement is { IsExternal: false })) {
            var files = type.Files.Where(f => !f.IsGenerated && places.IsInBlock(f.File)).Select(f => f.File)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            bindings.Add(new TypeBinding((helpers.Of(type) ?? type.Placement!).Part, type.Name, files.Count > 0 ? files : [type.File]));
            var instances = places.InstancesOf(type, files);
            if (instances.Count > 1) {
                type.SplitInstances = instances;
            }
        }
        return bindings;
    }

    static IEnumerable<AppType> TypesOf(LoadedFacts loaded, CurrentProject? current) {
        var isCurrent = ReferenceEquals(loaded.ProjectFacts, current?.ProjectFacts);
        return loaded.ProjectFacts.Files
            .SelectMany(file => file.Types.Select(facts => new TypeFile(loaded.FileOf(file), facts, file.IsGenerated)))
            .GroupBy(file => file.Facts.Name)
            .Select(group => new AppType(
                loaded.ProjectFacts.Project, [.. group], isCurrent ? () => current!.References(group.Key) : null));
    }
}
