namespace Umpire.CheckModel;

using Umpire.Config;

public sealed record StampScope(string Block, string Root, string Folder, StateFiles? State) {
    public string Path => StampFiles.PathOf(Root, Block);

    public string File => System.IO.Path.Combine(Folder, StampFiles.FileName(Path));

    public static StampScope Of(string block, string? state, string folder) {
        var full = BlockPath.Full(block);
        var files = StateFiles.Of(full, state);
        var root = state is not null && files is not null ? files.Root : full;
        return new StampScope(full, root, folder, files);
    }

    public StampState Read(string? loaded) =>
        new(File, Path, StampFiles.Read(File), Definition(loaded), Facts(), Configs());

    static string Text(string file) {
        try {
            return System.IO.File.Exists(file) ? StateFile.Read(file) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return "";
        }
    }

    string Definition(string? loaded) {
        if (State is null) {
            return "";
        }
        try {
            var name = StateModel.ArchitectureOf(State, Block, StateModel.OwnOf(State, Block), loaded);
            return name is not null && State.Architecture(name) is { } architecture ? Text(architecture.File) : "";
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return "";
        }
    }

    IReadOnlyList<StampText> Facts() => State is null
        ? []
        : [.. State.SnapshotsOf(Block).Select(s => new StampText(System.IO.Path.GetFileName(s.File), Text(s.File)))];

    IReadOnlyList<StampText> Configs() {
        var files = new[] { RootConfig.Find(Block)?.Config.FilePath, UmpireConfig.Find(Block).FilePath }
            .OfType<string>()
            .Select(System.IO.Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return [.. files.Select(file => new StampText(BlockPath.Of(Root, file), Text(file)))];
    }
}
