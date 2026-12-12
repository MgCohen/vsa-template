namespace Blocks.Infrastructure;

using Blocks.Domain;
using Facts.Infrastructure;
using Umpire.Config;
using Umpire.Engine.Versions;
using Umpire.IO;

public static class BlockProjects {
    public static IReadOnlyList<BlockProject> In(string folder, IReadOnlyList<string> innerFolders) =>
        [.. EntryFiles.SourceFolders(folder)
            .Where(sub => !innerFolders.Any(inner => PathText.IsAtOrUnder(sub, inner)))
            .SelectMany(sub => Directory.GetFiles(sub, "*.csproj"))
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(file => new BlockProject(DiskPath.Of(file), VersionSlots.UsesUmpire(file)))];

    public static bool HasConfigFile(string folder) => File.Exists(Path.Combine(folder, UmpireConfig.FileName));
}
