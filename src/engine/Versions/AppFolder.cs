namespace Umpire.Engine.Versions;

using Umpire.Config;
using Umpire.IO;

public static class AppFolder {
    public static string? Find(string start) {
        var folders = FolderWalk.Up(start).ToList();
        return folders.FirstOrDefault(folder => File.Exists(Path.Combine(folder, UmpireConfig.FileName)))
            ?? folders.FirstOrDefault(HasUmpireProject);
    }

    static bool HasUmpireProject(string folder) =>
        Directory.EnumerateFiles(folder, "*.csproj").Any(file => VersionSlots.UsesUmpire(file) || VersionSlots.UsesRemovedSdk(file));
}
