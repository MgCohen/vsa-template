namespace Operations.Infrastructure;

using Umpire.CheckModel;
using Umpire.Config;

public sealed class RunOptions {
    public bool FailFast { get; set; }

    public IReadOnlyList<string> References { get; set; } = [];

    public IReadOnlyList<string> IgnoredFolders { get; set; } = [];

    public bool ProjectChecks { get; set; } = true;

    public string? State { get; set; }

    public string? ConfiguredState { get; set; }

    public string? ConfiguredRoot { get; set; }

    public IReadOnlyList<string> Configs { get; set; } = [];

    public IReadOnlyList<string> Definitions { get; set; } = [];

    public string? Root => ConfiguredRoot ?? (State is null ? null : Path.GetDirectoryName(State));

    public void Apply(CheckSettings settings) {
        References = settings.References;
        IgnoredFolders = settings.IgnoredFolders;
        ProjectChecks = settings.ProjectChecks;
        ConfiguredState = settings.State;
        ConfiguredRoot = settings.Root;
        Configs = settings.Configs;
        Definitions = settings.Definitions;
    }

    // --state names the State/ folder. Else umpire.paths.state of the root config (default State). Null with neither.
    public void Use(string state, string bin) {
        State = state.Length > 0 ? Path.GetFullPath(state) : ConfiguredState;
    }

    // A used block shares the State/ folder of the job, unless it has its own root config outside the job root.
    public string StateOf(string block) =>
        OwnRootOutsideTheJob(block)?.StateFolder ?? State ?? RootConfig.StateFolderOf(block, null) ?? "";

    public string? Stamps => State is null ? null : StateLayout.For(State, Root).Stamps;

    RootConfig? OwnRootOutsideTheJob(string block) =>
        State == ConfiguredState && Root is { } root && RootConfig.Find(block) is { } own
        && !string.Equals(BlockPath.Full(root), BlockPath.Full(own.Folder), StringComparison.OrdinalIgnoreCase)
        && !BlockPath.IsUnder(root, own.Folder)
            ? own
            : null;
}
