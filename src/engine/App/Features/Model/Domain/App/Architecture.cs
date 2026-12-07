namespace Umpire.CheckModel;

using Umpire.Architecture;
using Umpire.IO;

public sealed record Architecture(Inputs Inputs, IReadOnlyList<ArchType> Types, Map Map) {
    readonly Dictionary<TypeRef, ArchType> byRef = Types.ToDictionary(t => t.Ref);
    readonly ILookup<string, ArchType> byName = Types.ToLookup(t => t.Ref.FullName, StringComparer.Ordinal);

    public Lineage Lineage { get; private init; } = new(Types);
    public string Block { get; private init; } = "";

    internal HashSet<string> Declared { get; private init; } = new(StringComparer.Ordinal);
    internal FolderPaths? Paths { get; private init; }

    public static Architecture Of(Inputs inputs, string block, IConceptChains chains) {
        var config = inputs.Config;
        var source = SourceTypes.Of(inputs.Facts);
        var lineage = new Lineage(source.All);
        var parts = Parts.Of(inputs.Definition, chains);
        var paths = new FolderPaths(
            block, [.. inputs.Definition.FolderAliases, .. config.FolderAliases],
            new IgnoredFolders(block, config.IgnoredFolders, config.Artifacts));
        var inner = config.InnerBlocks.Select(folder => BlockPath.In(block, folder)).ToList();
        var binder = new Binder(parts, paths, inner, lineage, source.Local);
        var types = source.Local.Where(binder.IsBound).ToList();
        var map = Map.Of(types, binder);
        return new Architecture(inputs, [.. types.Select(t => t.Type)], map) {
            Lineage = lineage,
            Block = block,
            Declared = source.Local.Where(t => t.Files.Count > 0)
                .Select(t => t.Ref.FullName).ToHashSet(StringComparer.Ordinal),
            Paths = paths,
        };
    }

    public ArchType? Find(TypeRef type) =>
        byRef.TryGetValue(type, out var exact) ? exact : byName[type.FullName].FirstOrDefault();

    internal bool Declares(string fullName) => Declared.Contains(fullName);

    internal bool IsIgnored(string file) => Paths?.IsIgnored(file) ?? false;
}
