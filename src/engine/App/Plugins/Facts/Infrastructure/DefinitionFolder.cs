namespace Facts.Infrastructure;

using Facts.Domain.Shared;
using Umpire.Config;
using Umpire.IO;

public sealed record DefinitionFolder(bool HasSource, bool HasProject) {
    public const string Tests = "Tests";
    const string TestProject = ".Tests.csproj";
    const string CurrentFolder = ".";
    static readonly string[] LargeFolders = ["node_modules"];
    static readonly EnumerationOptions OneLevel = new() {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System,
    };
    static readonly EnumerationOptions AllLevels = new() { AttributesToSkip = OneLevel.AttributesToSkip, RecurseSubdirectories = true };

    public static DefinitionFolder Of(string block, IReadOnlyList<string>? ignoredFolders = null) {
        var names = RootConfig.IgnoredIn(block);
        var files = FolderAliasConfig.Of(UmpireConfig.Find(block), block).DefinitionFolders(block)
            .SelectMany(OnDisk).SelectMany(folder => Files(folder, names))
            .Where(file => !ReadOptions.IsIgnored(PathText.Of(block, file), ignoredFolders ?? [])).Select(Path.GetExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new DefinitionFolder(files.Contains(".cs"), files.Contains(".csproj"));
    }

    public static IReadOnlyList<string> Below(string block, IReadOnlyList<string> ignoredFolders) {
        var own = FolderAliasConfig.Of(UmpireConfig.Find(block), block).DefinitionFolders(block).Select(Path.GetFullPath).ToList();
        return [.. WithSource(block, ignoredFolders).Where(folder => !own.Contains(folder, PathText.Comparer))];
    }

    public static IReadOnlyList<string> WithSource(string block, IReadOnlyList<string> ignoredFolders) {
        var skip = new Skip(block, ignoredFolders, RootConfig.IgnoredIn(block));
        return [.. Nested(Path.GetFullPath(block), skip)
            .Where(folder => Directory.EnumerateFiles(folder, "*.cs", AllLevels)
                .Any(file => !IsSkipped(skip, Path.GetDirectoryName(file)!, folder)))
            .Order(StringComparer.OrdinalIgnoreCase)];
    }

    public static bool IsSkippedSource(string block, string source, IReadOnlyList<string> ignoredFolders) {
        var relative = PathText.Of(block, source);
        return ReadOptions.IsIgnored(relative, ignoredFolders)
            || (!PathText.IsOutside(relative)
                && relative.Split(Path.DirectorySeparatorChar).Contains(Tests, StringComparer.OrdinalIgnoreCase));
    }

    static IEnumerable<string> Nested(string folder, Skip skip) =>
        !Directory.Exists(folder) ? [] : Directory.EnumerateDirectories(folder, "*", OneLevel)
            .Where(sub => !IsSkipped(skip, sub, folder) && !IsOtherRoot(sub))
            .SelectMany(sub => DefinitionType.IsFolderName(Path.GetFileName(sub)) ? [sub] : Nested(sub, skip));

    static bool IsSkipped(Skip skip, string folder, string top) =>
        ReadOptions.IsIgnored(PathText.Of(skip.Block, folder) + "/", skip.Folders)
        || PathText.Of(top, folder).Split(Path.DirectorySeparatorChar).Any(name =>
            name != CurrentFolder && (skip.Names.IsName(name)
                || string.Equals(name, Tests, StringComparison.OrdinalIgnoreCase)
                || LargeFolders.Contains(name, StringComparer.OrdinalIgnoreCase)));

    static bool IsOtherRoot(string folder) {
        var projects = Directory.EnumerateFiles(folder, "*.csproj", OneLevel).ToList();
        return projects.Any(project => project.EndsWith(TestProject, StringComparison.OrdinalIgnoreCase))
            || (projects.Count > 0 && File.Exists(Path.Combine(folder, UmpireConfig.FileName)));
    }

    static IEnumerable<string> OnDisk(string folder) {
        var parent = Path.GetDirectoryName(folder)!;
        return Directory.Exists(parent)
            ? Directory.GetDirectories(parent).Where(sub => IsName(sub, Path.GetFileName(folder)))
            : [];
    }

    static IEnumerable<string> Files(string folder, IgnoredFolders names) =>
        Directory.GetFiles(folder).Concat(Directory.GetDirectories(folder)
            .Where(sub => !names.IsName(Path.GetFileName(sub)) && !IsName(sub, Tests))
            .SelectMany(sub => Files(sub, names)));

    static bool IsName(string folder, string name) =>
        string.Equals(Path.GetFileName(folder), name, StringComparison.OrdinalIgnoreCase);

    sealed record Skip(string Block, IReadOnlyList<string> Folders, IgnoredFolders Names);
}
