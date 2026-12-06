namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;

public sealed record Architecture(Inputs Inputs, IReadOnlyList<ArchType> Types, Map Map) {
    public static Architecture Of(Inputs inputs, string block, IConceptChains chains) {
        var config = inputs.Config;
        var source = SourceTypes.Of(inputs.Facts);
        var lineage = new Lineage(source.All);
        var parts = Parts.Of(inputs.Definition, chains);
        var paths = new FolderPaths(
            block, [.. inputs.Definition.FolderAliases, .. config.FolderAliases], config.IgnoredFolders);
        var inner = config.InnerBlocks.Select(folder => BlockPath.In(block, folder)).ToList();
        var binder = new Binder(parts, paths, inner, lineage, source.Local);
        var types = source.Local.Where(binder.IsBound).ToList();
        return new Architecture(inputs, [.. types.Select(t => t.Type)], Map.Of(parts, types, binder));
    }
}
