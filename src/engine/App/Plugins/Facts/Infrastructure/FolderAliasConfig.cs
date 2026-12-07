namespace Facts.Infrastructure;

using Facts.Domain.Shared;
using Umpire.Architecture;
using Umpire.IO;
using Umpire.Config;

public sealed record FolderAliasConfig(IReadOnlyList<FolderAlias> Aliases, IReadOnlyList<string> BadKeys) {
    public const string Key = "umpire.check.folder_aliases";
    const string BlockRoot = ".";

    public static FolderAliasConfig None { get; } = new([], []);

    public static FolderAliasConfig Of(UmpireConfig config, string blockFolder) {
        if (config.FilePath is not { } file || !IsBlockFolder(Path.GetDirectoryName(file)!, blockFolder)) {
            return None;
        }
        var aliases = new List<FolderAlias>();
        var bad = new List<string>();
        foreach (var pair in config.Lists(Key)) {
            if (pair.Value is null) {
                bad.Add(pair.Key);
                continue;
            }
            aliases.AddRange(pair.Value.Select(target => new FolderAlias(Normal(pair.Key), Normal(target))));
        }
        return new FolderAliasConfig(aliases, bad);
    }

    public static string Normal(string folder) => PathText.Normal(folder) is var path && path == BlockRoot ? "" : path;

    public string DefinitionBlock(string blockFolder, string folder) {
        var relative = Normal(PathText.Of(blockFolder, folder));
        var definition = relative.Length == 0 ? DefinitionType.FolderName : $"{relative}/{DefinitionType.FolderName}";
        return Aliases.Any(a => IsAlias(a, relative, "") || IsAlias(a, definition, DefinitionType.FolderName)
            || (DefinitionType.IsFolderName(a.As) && PathText.IsInSlashFolder(relative + "/", a.Folder)))
            ? blockFolder
            : folder;
    }

    public string? BlockOfAliasedSource(string blockFolder, string source) {
        var relative = Normal(PathText.Of(blockFolder, source));
        return Aliases.Any(a => DefinitionType.IsFolderName(a.As) && PathText.IsInSlashFolder(relative, a.Folder))
            ? blockFolder
            : null;
    }

    public IReadOnlyList<string> DefinitionFolders(string blockFolder) => [
        Path.Combine(blockFolder, DefinitionType.FolderName),
        .. Aliases.Where(a => a.As.Length == 0).Select(a => Path.Combine(blockFolder, a.Folder, DefinitionType.FolderName)),
        .. Aliases.Where(a => DefinitionType.IsFolderName(a.As)).Select(a => Path.Combine(blockFolder, a.Folder))];

    static bool IsAlias(FolderAlias alias, string folder, string target) =>
        PathText.Equal(alias.Folder, folder) && string.Equals(alias.As, target, StringComparison.OrdinalIgnoreCase);

    static bool IsBlockFolder(string configFolder, string blockFolder) =>
        PathText.Equal(PathText.Full(configFolder), PathText.Full(blockFolder));
}
