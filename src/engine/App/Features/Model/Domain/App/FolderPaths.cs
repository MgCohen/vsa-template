namespace Umpire.CheckModel;

using Umpire.IO;

sealed class FolderPaths(string block, IReadOnlyList<FolderAlias> aliases, IgnoredFolders ignored) {
    public bool IsInBlock(string file) => BlockPath.IsUnder(block, file);

    public bool IsRead(string file) =>
        IsInBlock(file) && (aliases.Count == 0 || aliases.Any(alias => Aliased(alias, BlockPath.Of(block, file)) is not null));

    public bool IsIgnored(string file) => ignored.Contains(BlockPath.Of(block, file));

    public IReadOnlyList<string> Of(string file) {
        var relative = BlockPath.Of(block, file);
        if (!IsInBlock(file) || ignored.Contains(relative)) {
            return [];
        }
        return aliases.Count == 0 ? [relative] : [.. aliases.Select(alias => Aliased(alias, relative)).OfType<string>()];
    }

    static string? Aliased(FolderAlias alias, string relative) => PathText.Aliased(relative, alias.Folder, alias.As);
}
