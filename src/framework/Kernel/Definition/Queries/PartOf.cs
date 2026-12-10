namespace Umpire.Architecture;

using Umpire.IO;
using Umpire.Utility;

sealed class PartOf {
    readonly ResolvedDefinition resolved;
    readonly IReadOnlyList<Part> folderParts;
    readonly IReadOnlyList<Part> blockPlaces;
    readonly IReadOnlyList<Part> dllPlaces;
    readonly IReadOnlyList<FolderAlias> aliases;
    readonly string blockFolder;
    readonly IReadOnlyList<string> innerBlocks;
    readonly IgnoredFolders ignored;
    readonly Lineage lineage;
    readonly Dictionary<Type, HashSet<string>> takenBy = [];

    PartOf(
        ResolvedDefinition resolved, IReadOnlyList<SourceType> types, Lineage lineage, string blockFolder,
        IReadOnlyList<string> innerBlocks, IReadOnlyList<FolderAlias> folderAliases) {
        this.resolved = resolved;
        this.lineage = lineage;
        foreach (var taker in resolved.Parts.Where(p => p.TakenByType is not null).Select(p => p.TakenByType!).Distinct()) {
            takenBy[taker] = new HashSet<string>(
                types.Where(t => Is(t, taker)).SelectMany(t => lineage.ChainArgs(t.Type)).Select(a => a.FullName),
                StringComparer.Ordinal);
        }
        folderParts = [.. resolved.Parts.Where(p => !p.IsExternal && (p.HasFolder || p.IsGroup))];
        blockPlaces = [.. folderParts.Where(p => p.IsBlockPlace)];
        dllPlaces = [.. folderParts.Where(p => (p.IsBlockPlace || p.IsKernelRoot) && !p.IsGroup && p.Concept is Blocks.Block && p.Children.Count > 0)];
        aliases = [.. resolved.Config.FolderAliases, .. folderAliases];
        this.blockFolder = blockFolder;
        this.innerBlocks = [.. innerBlocks.Select(Path.GetFullPath)];
        ignored = IgnoredFolders.Default;
    }

    public static Bindings Bind(
        ResolvedDefinition resolved, IReadOnlyList<SourceType> types, Lineage lineage, string blockFolder,
        IReadOnlyList<string> innerBlocks, IReadOnlyList<FolderAlias> folderAliases) {
        var partOf = new PartOf(resolved, types, lineage, blockFolder, innerBlocks, folderAliases);
        var bound = new List<Binding>();
        var unmapped = new List<UnmappedType>();
        foreach (var type in types) {
            partOf.Place(type, bound, unmapped);
        }
        return new Bindings(partOf.FollowUsers(bound), unmapped, lineage);
    }

    bool Is(SourceType type, Type target) => lineage.Is(type.Type, target.FullName!);

    static string OwnName(TypeRef type) =>
        type.FullName.Contains('+') ? type.FullName.Substring(type.FullName.LastIndexOf('+') + 1) : type.Name;

    void Place(SourceType type, List<Binding> bound, List<UnmappedType> unmapped) {
        if (CompilerNames.IsGenerated(OwnName(type.Ref))) {
            return;
        }
        var external = resolved.ExternalPart(type.Ref.Assembly, type.Ref.FullName);
        if (type.Files.Count == 0) {
            if (external is not null) {
                bound.Add(ExternalBinding(type, external));
            }
            return;
        }
        var file = Path.GetFullPath(type.File);
        var relative = PathText.SlashOf(blockFolder, file);
        var paths = PathsInBlock(relative);
        if (paths.Count == 0) {
            if (external is not null) {
                bound.Add(InPlacedBlock(file, type) ?? ExternalBinding(type, external));
            }
            return;
        }
        if (ignored.Contains(relative)) {
            return;
        }
        if (InInnerBlock(file)) {
            if (BlockPlace(paths) is { } place) {
                bound.Add(BindTo(place, type));
            }
            return;
        }
        if (TopFile(paths, type) is { } top) {
            bound.Add(new Binding(type, top, new Dictionary<string, string>()));
            return;
        }
        var match = Folder(paths);
        if (match is null || match.IsUndeclaredGroupFolder) {
            unmapped.Add(new UnmappedType(type));
        } else {
            bound.Add(BindTo(match, type));
        }
    }

    static Binding ExternalBinding(SourceType type, Part external) => new(type, external, new Dictionary<string, string>());

    Binding? InPlacedBlock(string file, SourceType type) {
        var segments = file.Replace('\\', '/').Split('/');
        var found = dllPlaces
            .SelectMany(place => RootsOf(place, segments).Select(rest => new PlacedRoot(place, rest)))
            .ToList();
        var places = found.Select(f => f.Place).Distinct().ToList();
        if (places.Count > 1) {
            throw new InvalidOperationException(
                $"{type.Ref.FullName} ({file}) is in the folders of {string.Join(" and ", places.Select(p => p.Name))}. "
                + "The engine looked in the source paths of a DLL and found two block roots. "
                + "Give one block record a longer Folder, for example \"Vsa/Kernel\".");
        }
        if (found.Count == 0) {
            return null;
        }
        var root = found[0];
        var relative = $"{root.Place.Path}/{root.Rest}";
        var match = Folder([relative], root.Place);
        return match is null ? null : BindTo(match, type) with { FromDll = true };
    }

    static IEnumerable<string> RootsOf(Part place, string[] segments) {
        var root = (place.Folder ?? "").Split('/');
        var bodyFolders = place.Children
            .Where(c => c.HasFolder && c.Path.Length > place.Path.Length)
            .Select(c => c.Path.Substring(place.Path.Length + 1).Split('/')[0]);
        var bodyFolderNames = new HashSet<string>(bodyFolders, StringComparer.OrdinalIgnoreCase);
        for (var start = 0; start + root.Length < segments.Length - 1; start++) {
            var next = segments[start + root.Length];
            if (root.Select((s, i) => string.Equals(s, segments[start + i], StringComparison.OrdinalIgnoreCase)).All(x => x)
                && bodyFolderNames.Contains(next)) {
                yield return string.Join("/", segments.Skip(start + root.Length));
            }
        }
    }

    sealed record PlacedRoot(Part Place, string Rest);

    Part? TopFile(IReadOnlyList<string> paths, SourceType type) {
        if (!paths.Any(path => !path.Contains('/'))) {
            return null;
        }
        var top = resolved.Root.Children.FirstOrDefault(p => p.Concept is Blocks.App && !p.HasFolder) ?? resolved.Root;
        var part = Select(top, type);
        return part == resolved.Root ? null : part;
    }

    bool InInnerBlock(string file) => innerBlocks.Any(folder => PathText.IsUnder(folder, file));

    FolderMatch? BlockPlace(IReadOnlyList<string> paths) => paths
        .Select(PathText.FoldersOf)
        .SelectMany(folders => blockPlaces
            .Select(p => new FolderMatch(p, p.Path.Split('/'), folders))
            .Where(m => m.Matches))
        .OrderByDescending(m => m.Pattern.Length)
        .FirstOrDefault();

    List<string> PathsInBlock(string relative) {
        if (PathText.IsOutside(relative)) {
            return [];
        }
        return aliases.Count == 0 ? [relative] : AliasedPaths(relative);
    }

    List<string> AliasedPaths(string relative) =>
        [.. aliases.Select(alias => PathText.Aliased(relative, alias.Folder, alias.As)).OfType<string>()];

    FolderMatch? Folder(IReadOnlyList<string> paths, Part? within = null) => paths
        .Select(PathText.FoldersOf)
        .SelectMany(folders => folderParts
            .Where(p => within is null || p.SelfAndAncestors().Contains(within))
            .Select(p => new FolderMatch(p, p.Path.Split('/'), folders))
            .Where(m => m.Matches))
        .OrderByDescending(m => m.Pattern.Length)
        .ThenBy(m => m.Pattern.Count(segment => segment.StartsWith("{", StringComparison.Ordinal)))
        .FirstOrDefault();

    Binding BindTo(FolderMatch match, SourceType type) {
        var part = Select(match.Part, type);
        var values = part.Groups.ToDictionary(i => i.Name, i => match.Folders[i.Path.Split('/').Length - 1]);
        return new Binding(type, part, values);
    }

    Part Select(Part folderPart, SourceType type) {
        var shared = ParentFolderChildren(folderPart).Where(p => p.Types.Any(t => Is(type, t)) || IsTaken(p, type)).ToList();
        if (shared.Count > 1) {
            throw new InvalidOperationException(
                $"{type.Ref.FullName} matches {string.Join(" and ", shared.Select(p => p.Name))}, which share one folder. Give each part a different type.");
        }
        return shared.Count == 1 ? shared[0] : folderPart;
    }

    bool IsTaken(Part part, SourceType type) =>
        part.TakenByType is { } taker && takenBy.TryGetValue(taker, out var taken) && taken.Contains(type.Ref.FullName);

    List<Binding> FollowUsers(List<Binding> bound) {
        var changed = true;
        while (changed) {
            changed = FollowOnce(bound);
        }
        return bound;
    }

    bool FollowOnce(List<Binding> bound) {
        var changed = false;
        for (var i = 0; i < bound.Count; i++) {
            if (UserPart(bound, bound[i]) is { } target) {
                bound[i] = bound[i] with { Part = target, FollowsUser = true };
                changed = true;
            }
        }
        return changed;
    }

    Part? UserPart(IReadOnlyList<Binding> bound, Binding helper) {
        var shared = ParentFolderChildren(helper.Part).ToList();
        if (shared.Count == 0) {
            return null;
        }
        var neighbors = bound.Where(b => shared.Contains(b.Part) && b.Path == helper.Path).ToList();
        var users = neighbors.Where(b => MentionsOf(b.Type).Contains(helper.Type.Ref.FullName)).Select(b => b.Part).Distinct();
        return users.OrderBy(p => p.Types.Count == 0).ThenBy(shared.IndexOf).FirstOrDefault() ?? BasePart(neighbors, helper);
    }

    static IEnumerable<string> MentionsOf(SourceType type) =>
        type.Type.Relations.Where(r => r.Kind == RelationKind.Mention).Select(r => r.Target.FullName);

    Part? BasePart(IReadOnlyList<Binding> neighbors, Binding helper) => lineage.Of(helper.Type.Type)
        .Skip(1)
        .Select(name => neighbors.FirstOrDefault(b => b.Type.Ref.FullName == name.FullName))
        .FirstOrDefault(b => b is not null)?.Part;

    static IEnumerable<Part> ParentFolderChildren(Part part) =>
        part.Children.Where(c => !c.HasFolder && !c.IsGroup).SelectMany(c => new[] { c }.Concat(ParentFolderChildren(c)));

    sealed record FolderMatch(Part Part, string[] Pattern, string[] Folders) {
        public bool Matches => Pattern.Length <= Folders.Length && Pattern.Select((s, i) => Fits(s, Folders[i])).All(x => x);

        public bool IsUndeclaredGroupFolder => Part.IsGroup && Folders.Length > Pattern.Length;

        static bool Fits(string pattern, string folder) =>
            pattern.StartsWith("{", StringComparison.Ordinal) || string.Equals(pattern, folder, StringComparison.OrdinalIgnoreCase);
    }
}
