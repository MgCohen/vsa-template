namespace Umpire.CheckModel;

using System.Text;
using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.Utility;

public sealed record StampScope(string Block, string Root, string Folder, StateFiles State, IReadOnlyList<string> JobConfigs) {
    const string CarriageReturn = "\r\n";
    const string LineFeed = "\n";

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

    public StampState Read(string? loaded, JsonFileRepository<StampRecord, string> stamps) =>
        new(File, Path, StampFiles.Read(stamps, Path), true, Definition(loaded), Facts(), Configs());

    public StampState ReadDefinition(string? loaded) => new(File, Path, null, true, Definition(loaded), [], []);

    static string Text(string file) {
        try {
            return System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return Guid.NewGuid().ToString();
        }
    }

    string Definition(string? loaded) {
        try {
            var name = StateModel.DefinitionNameOf(State, Block, StateModel.OwnOf(State, Block), loaded);
            return name is not null && State.Definition(name) is { } definition ? HashOf(Text(definition.File)) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return Guid.NewGuid().ToString();
        }
    }

    IReadOnlyList<StampInput> Facts() {
        return [.. Files(State.Layout.Facts, StateLayout.FactsExtension)
            .Select(file => new StampInput(System.IO.Path.GetFileName(file), HashOf(Text(file))))];
    }

    IReadOnlyList<StampInput> Configs() {
        var files = new[] { RootConfig.Find(Block)?.Config.FilePath, UmpireConfig.Find(Block).FilePath }
            .Concat(JobConfigs)
            .Concat(InnerConfigs())
            .OfType<string>()
            .Select(System.IO.Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return [.. files.Select(file => new StampInput(RelativePath.Of(Root, file).Replace('\\', '/'), HashOf(Text(file))))];
    }

    IReadOnlyList<string> InnerConfigs() {
        try {
            return Directory.Exists(Block) ? [.. SourceFiles.ConfigFiles(Block)] : [];
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return [Guid.NewGuid().ToString()];
        }
    }

    static IEnumerable<string> Files(string folder, string extension) => Directory.Exists(folder)
        ? Directory.GetFiles(folder, "*" + extension).OrderBy(file => System.IO.Path.GetFileName(file), StringComparer.Ordinal)
        : [];
}
