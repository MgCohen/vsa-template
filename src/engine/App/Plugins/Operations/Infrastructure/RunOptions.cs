namespace Operations.Infrastructure;

using Umpire.CheckModel;
using Umpire.Config;

public sealed class RunOptions {
    public bool FailFast { get; set; }

    public CheckSettings Settings { get; private set; } = new([], [], ProjectChecks: true);

    public IReadOnlyList<string> References => Settings.References;

    public IReadOnlyList<string> IgnoredFolders => Settings.IgnoredFolders;

    public bool ProjectChecks => Settings.ProjectChecks;

    public IReadOnlyList<string> Configs => Settings.Configs;

    public IReadOnlyList<string> Definitions => Settings.Definitions;

    public string? State { get; set; }

    public string? Root => Settings.Root ?? (State is null ? null : Path.GetDirectoryName(State));

    // --state names the State/ folder. Else umpire.paths.state of the root config (default State). Null with neither.
    public void Use(CheckSettings settings, string state) {
        Settings = settings;
        State = state.Length > 0 ? Path.GetFullPath(state) : settings.State;
    }

    // A used block shares the State/ folder of the job, unless it has its own root config outside the job root.
    public string StateOf(string block) =>
        OwnRootOutsideTheJob(block)?.StateFolder ?? State ?? RootConfig.StateFolderOf(block, null) ?? "";

    public string? Stamps => State is null ? null : StateLayout.For(State, Root).Stamps;

    RootConfig? OwnRootOutsideTheJob(string block) =>
        State == Settings.State && Root is { } root && RootConfig.Find(block) is { } own
        && !string.Equals(BlockPath.Full(root), BlockPath.Full(own.Folder), StringComparison.OrdinalIgnoreCase)
        && !BlockPath.IsUnder(root, own.Folder)
            ? own
            : null;
}
