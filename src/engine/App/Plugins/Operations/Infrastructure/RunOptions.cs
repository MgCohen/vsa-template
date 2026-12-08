namespace Operations.Infrastructure;

using Umpire.Config;

public sealed class RunOptions {
    public bool FailFast { get; set; }

    public CheckSettings Settings { get; private set; } = new([], [], ProjectChecks: true);

    public IReadOnlyList<string> References => Settings.References;

    public IReadOnlyList<string> IgnoredFolders => Settings.IgnoredFolders;

    public bool ProjectChecks => Settings.ProjectChecks;

    public IReadOnlyList<string> Configs => Settings.Configs;

    public string? State { get; set; }

    public string? Root => Settings.Root ?? (State is null ? null : Path.GetDirectoryName(State));

    // --state names the State/ folder. Else umpire.paths.state of the root config (default State). Null with neither.
    public void Use(CheckSettings settings, string state) {
        Settings = settings;
        State = state.Length > 0 ? Path.GetFullPath(state) : settings.State;
    }

    // A used block shares the State/ folder of the job.
    public string StateOf(string block) => State ?? RootConfig.StateFolderOf(block, null) ?? "";

    public string? Stamps => State is null ? null : StateLayout.For(State, Root).Stamps;
}
