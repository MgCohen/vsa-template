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

    internal bool HasSourceUnder(string blockFolder, Umpire.IO.IgnoredFolders ignoredFolders) {
        var prefix = blockFolder + System.IO.Path.DirectorySeparatorChar;
        var ignored = ignoredFolders.At(blockFolder);
        return Documents
            .Where(System.IO.Path.IsPathRooted)
            .Select(System.IO.Path.GetFullPath)
            .Any(file => file.StartsWith(prefix, Umpire.IO.PathText.Comparison)
                && !ignored.Contains(file));
    }
}
