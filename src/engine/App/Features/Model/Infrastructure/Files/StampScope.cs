namespace Umpire.CheckModel;

using System.Text;
using System.Text.RegularExpressions;
using Umpire.Config;
using Umpire.Utility;

public sealed record StampScope(string Block, string Root, string Folder, StateFiles State, IReadOnlyList<string> JobConfigs) {
    const string LibraryPrefix = "libraries/";
    const string CarriageReturn = "\r\n";
    const string LineFeed = "\n";
    const string NoRoot = "\"root\":\"\"";
    static readonly Regex RootField = new(@"""root""\s*:\s*""(?:[^""\\]|\\.)*""", RegexOptions.Compiled);

    public string Path => StampFiles.PathOf(Root, Block);

    public string File => System.IO.Path.Combine(Folder, StampFiles.FileName(Path));

    public static StampScope Of(string block, string state, string folder, string root, IReadOnlyList<string> jobConfigs) {
        var full = BlockPath.Full(block);
        var files = StateFiles.Of(full, state) ?? StateFiles.At(state, root);
        return new StampScope(full, BlockPath.Full(root), folder, files, jobConfigs);
    }

    public static StampState NoState(string block) => new("", BlockPath.Full(block), null, false, "", [], []);

    public static string HashOf(string text) =>
        PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(text.Replace(CarriageReturn, LineFeed)));

    public static string FactsHashOf(string text) => HashOf(RootField.Replace(text, NoRoot));

    public StampState Read(string? loaded) =>
        new(File, Path, StampFiles.Read(File), true, Definition(loaded), Facts(), Configs());

    public StampState ReadDefinition(string? loaded) => new(File, Path, null, true, Definition(loaded), [], []);

    static string Text(string file) {
        try {
            return System.IO.File.Exists(file) ? StateFile.Read(file) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return Guid.NewGuid().ToString();
        }
    }

    string Definition(string? loaded) {
        try {
            var name = StateModel.ArchitectureOf(State, Block, StateModel.OwnOf(State, Block), loaded);
            return name is not null && State.Architecture(name) is { } architecture ? HashOf(Text(architecture.File)) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return Guid.NewGuid().ToString();
        }
    }

    IReadOnlyList<StampInput> Facts() {
        var snapshots = Files(State.Layout.Snapshots, StateLayout.SnapshotExtension)
            .Select(file => new StampInput(System.IO.Path.GetFileName(file), FactsHashOf(Text(file))));
        var libraries = StateModel.ShippedLibraries()
            .Select(file => new StampInput(LibraryPrefix + System.IO.Path.GetFileName(file), HashOf(Text(file))));
        return [.. snapshots, .. libraries];
    }

    IReadOnlyList<StampInput> Configs() {
        var files = new[] { RootConfig.Find(Block)?.Config.FilePath, UmpireConfig.Find(Block).FilePath }
            .Concat(JobConfigs)
            .OfType<string>()
            .Select(System.IO.Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return [.. files.Select(file => new StampInput(RelativePath.Of(Root, file).Replace('\\', '/'), HashOf(Text(file))))];
    }

    static IEnumerable<string> Files(string folder, string extension) => Directory.Exists(folder)
        ? Directory.GetFiles(folder, "*" + extension).OrderBy(file => System.IO.Path.GetFileName(file), StringComparer.Ordinal)
        : [];
}
