namespace Facts.Infrastructure;

using Facts.Domain.Shared;
using Umpire.Config;
using Umpire.IO;

public sealed record DefinitionFolder(bool HasSource, bool HasProject) {
    public const string Tests = "Tests";
    const string TestProject = ".Tests.csproj";
    static readonly string[] LargeFolders = ["node_modules"];
    static readonly EnumerationOptions OneLevel = new() {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System,
    };
    static readonly EnumerationOptions AllLevels = new() { AttributesToSkip = OneLevel.AttributesToSkip, RecurseSubdirectories = true };

    public static DefinitionFolder Of(string block, IReadOnlyList<string>? ignoredFolders = null) {
        var ignored = RootConfig.IgnoredIn(block, ignoredFolders);
        var files = FolderAliasConfig.Of(UmpireConfig.Find(block), block).DefinitionFolders(block)
            .SelectMany(OnDisk).SelectMany(folder => Files(folder, ignored))
            .Where(file => !ignored.Contains(file)).Select(Path.GetExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new DefinitionFolder(files.Contains(".cs"), files.Contains(".csproj"));
    }

    public static IReadOnlyList<string> Below(string block, IReadOnlyList<string> ignoredFolders) {
        var own = FolderAliasConfig.Of(UmpireConfig.Find(block), block).DefinitionFolders(block).Select(Path.GetFullPath).ToList();
        return [.. WithSource(block, ignoredFolders).Where(folder => !own.Contains(folder, PathText.Comparer))];
    }

    public static IReadOnlyList<string> WithSource(string block, IReadOnlyList<string> ignoredFolders) {
        var ignored = RootConfig.IgnoredIn(block, ignoredFolders);
        return [.. Nested(Path.GetFullPath(block), ignored)
            .Where(folder => Directory.EnumerateFiles(folder, "*.cs", AllLevels)
                .Any(file => !IsSkipped(ignored, Path.GetDirectoryName(file)!, folder)))
            .Order(StringComparer.OrdinalIgnoreCase)];
    }

    // The caller makes ignored one time (RootConfig.IgnoredIn reads the disk) and gives it for each path.
    internal static bool IsSkippedSource(string block, string source, IgnoredFolders ignored) =>
        ignored.Contains(source) || IsInTests(block, source);

    internal static bool IsSkippedFolder(string block, string folder, IgnoredFolders ignored) =>
        ignored.ContainsFolder(folder) || IsInTests(block, folder);

    static bool IsInTests(string block, string path) {
        var relative = PathText.Of(block, path);
        return !PathText.IsOutside(relative)
            && relative.Split(Path.DirectorySeparatorChar).Contains(Tests, StringComparer.OrdinalIgnoreCase);
    }

    static IEnumerable<string> Nested(string folder, IgnoredFolders ignored) =>
        !Directory.Exists(folder) ? [] : Directory.EnumerateDirectories(folder, "*", OneLevel)
            .Where(sub => !IsSkipped(ignored, sub, folder) && !IsOtherRoot(sub))
            .SelectMany(sub => DefinitionType.IsFolderName(Path.GetFileName(sub)) ? [sub] : Nested(sub, ignored));

    static bool IsSkipped(IgnoredFolders ignored, string folder, string top) =>
        ignored.ContainsFolder(folder)
        || PathText.Of(top, folder).Split(Path.DirectorySeparatorChar).Any(name =>
            string.Equals(name, Tests, StringComparison.OrdinalIgnoreCase)
            || LargeFolders.Contains(name, StringComparer.OrdinalIgnoreCase));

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

    static IEnumerable<string> Files(string folder, IgnoredFolders ignored) =>
        Directory.GetFiles(folder).Concat(Directory.GetDirectories(folder)
            .Where(sub => !ignored.IsName(Path.GetFileName(sub)) && !IsName(sub, Tests))
            .SelectMany(sub => Files(sub, ignored)));

    static bool IsName(string folder, string name) =>
        string.Equals(Path.GetFileName(folder), name, StringComparison.OrdinalIgnoreCase);
}
