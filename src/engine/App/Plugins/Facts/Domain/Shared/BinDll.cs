namespace Facts.Domain.Shared;

public sealed record BinDll(
    string Path, string Name, bool IsShared, IReadOnlyList<string> References, IReadOnlyList<string> Documents,
    IReadOnlyList<TypeSource> Types, IReadOnlyList<AppClass> AppClasses, bool IsProject = false) {
    public IReadOnlyList<DefinitionType> Definitions { get; init; } = [];

    public IReadOnlyList<UnloadedType> Unloaded { get; init; } = [];

    public static bool IsSystem(string name) =>
        name is "netstandard" or "mscorlib"
        || name.StartsWith("System", StringComparison.Ordinal)
        || name.StartsWith("Microsoft.", StringComparison.Ordinal);

    public bool HasSourceUnder(string blockFolder, IReadOnlyList<string>? ignoredFolders = null) {
        var prefix = blockFolder + System.IO.Path.DirectorySeparatorChar;
        var ignored = Umpire.Config.RootConfig.IgnoredIn(blockFolder, ignoredFolders);
        return Documents
            .Where(System.IO.Path.IsPathRooted)
            .Select(System.IO.Path.GetFullPath)
            .Any(file => file.StartsWith(prefix, Umpire.IO.PathText.Comparison)
                && !ignored.Contains(file));
    }
}
