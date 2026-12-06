namespace Umpire.CheckModel;

using Umpire.Architecture;

sealed class Binder {
    readonly IReadOnlyList<Part> parts;
    readonly IReadOnlyList<Part> folderParts;
    readonly IReadOnlyList<Part> blockPlaces;
    readonly IReadOnlyList<string> innerBlocks;
    readonly FolderPaths paths;
    readonly Lineage lineage;
    readonly Dictionary<string, HashSet<string>> takenBy = new(StringComparer.Ordinal);
    readonly Dictionary<TypeRef, SharedFolder> conflicts = [];

    public Binder(IReadOnlyList<Part> parts, FolderPaths paths, IReadOnlyList<string> innerBlocks, Lineage lineage,
        IReadOnlyList<SourceType> types) {
        this.parts = parts;
        this.paths = paths;
        this.innerBlocks = innerBlocks;
        this.lineage = lineage;
        folderParts = [.. parts.Where(p => !p.IsExternal && (p.HasFolder || p.IsGroup))];
        blockPlaces = [.. folderParts.Where(p => p.IsBlockPlace)];
        foreach (var taker in parts.Select(p => p.TakenBy).OfType<TypeName>().Distinct()) {
            takenBy[taker.FullName] = new HashSet<string>(
                types.Where(t => lineage.Is(t.Type, taker.FullName))
                    .SelectMany(t => Lineage.BaseArgs(t.Type))
                    .Select(a => a.FullName),
                StringComparer.Ordinal);
        }
    }

    public IReadOnlyList<SharedFolder> Conflicts => [.. conflicts.Values];

    public bool IsInBlock(string file) => paths.IsRead(file) && !paths.IsIgnored(file) && paths.Of(file).Count > 0;

    public bool IsInInnerBlock(string file) => innerBlocks.Any(folder => BlockPath.IsUnder(folder, file));

    public bool IsBound(SourceType type) =>
        type.Files.Count > 0 && !type.Ref.Name.StartsWith("<", StringComparison.Ordinal) && IsInBlock(type.File);

    public Bound? Bind(SourceType type) {
        var inBlock = paths.Of(type.File);
        if (IsInInnerBlock(type.File)) {
            return FolderFit.Best(inBlock, blockPlaces) is { } place ? BindTo(place, type) : null;
        }
        if (TopPart(inBlock, type) is { } top) {
            return new Bound(top, Bound.NoValues);
        }
        var match = FolderFit.Best(inBlock, folderParts);
        return match is { IsUndeclaredGroupFolder: false } ? BindTo(match, type) : null;
    }

    public IReadOnlyList<string> FilesOf(SourceType type) {
        var files = type.Files.Where(IsInBlock).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return files.Count > 0 ? files : [type.File];
    }

    public IReadOnlyList<IReadOnlyList<TypeRef>> Follow(
        IReadOnlyList<SourceType> types, Dictionary<SourceType, Bound> bound) {
        var shared = types.Where(t => bound.ContainsKey(t) && IsShared(bound[t].Part));
        var groups = new List<IReadOnlyList<TypeRef>>();
        foreach (var neighbors in shared.GroupBy(t => bound[t].Path)) {
            var list = neighbors.ToList();
            groups.Add([.. list.Select(t => t.Ref)]);
            var changed = true;
            while (changed) {
                changed = false;
                foreach (var helper in list) {
                    if (UserPart(list, helper, bound) is { } part) {
                        bound[helper] = bound[helper].Follow(part);
                        changed = true;
                    }
                }
            }
        }
        return groups;
    }

    static bool IsShared(Part part) => part.IsInParentFolder || part.InThisFolder.Count > 0;

    Bound BindTo(FolderFit match, SourceType type) {
        var part = Shared(match.Part.InThisFolder, type) ?? match.Part;
        return new Bound(part, match.ValuesOf(part));
    }

    Part? Shared(IReadOnlyList<Part> inFolder, SourceType type) {
        var shared = inFolder.Where(p => p.Types.Any(t => lineage.Is(type.Type, t.FullName)) || IsTaken(p, type)).ToList();
        if (shared.Count > 1) {
            conflicts.TryAdd(type.Ref, new SharedFolder(type.Ref, type.File, shared));
        }
        return shared.FirstOrDefault();
    }

    bool IsTaken(Part part, SourceType type) =>
        part.TakenBy is { } taker
        && takenBy.TryGetValue(taker.FullName, out var taken)
        && taken.Contains(type.Ref.FullName);

    Part? TopPart(IReadOnlyList<string> inBlock, SourceType type) {
        if (inBlock.All(path => path.Contains('/'))) {
            return null;
        }
        var top = parts.FirstOrDefault(p => p is { IsApp: true, HasFolder: false, Parent: null });
        var inFolder = top?.InThisFolder
            ?? [.. parts
                .Where(p => p is { Parent: null, IsInParentFolder: true })
                .SelectMany(p => new[] { p }.Concat(p.InThisFolder))];
        return Shared(inFolder, type) ?? top;
    }

    Part? UserPart(IReadOnlyList<SourceType> neighbors, SourceType helper, Dictionary<SourceType, Bound> bound) {
        var shared = bound[helper].Part.InThisFolder.ToList();
        if (shared.Count == 0) {
            return null;
        }
        var users = neighbors.Where(n => shared.Contains(bound[n].Part)).ToList();
        var mentioned = users.Where(n => n.Mentions(helper.Ref)).Select(n => bound[n].Part).Distinct()
            .OrderBy(p => p.Types.Count == 0).ThenBy(shared.IndexOf).FirstOrDefault();
        if (mentioned is not null) {
            return mentioned;
        }
        var based = lineage.Of(helper.Type).Skip(1)
            .Select(b => users.FirstOrDefault(n => n.Ref.FullName == b.FullName))
            .FirstOrDefault(n => n is not null);
        return based is null ? null : bound[based].Part;
    }
}
