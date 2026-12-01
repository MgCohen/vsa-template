namespace Operations.Infrastructure;

using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.Config;

public sealed class RunOptions {
    const string ArtifactsFolder = "artifacts~";
    const string ChecksFolder = "umpire-checks";
    const string RunStampName = ".umpire-check";
    const string StampExtension = ".stamp";

    public bool FailFast { get; set; }

    public IReadOnlyList<string> References { get; set; } = [];

    public string? SourceRoot { get; set; }

    public IReadOnlyList<string> IgnoredFolders { get; set; } = [];

    public bool ProjectChecks { get; set; } = true;

    public string? State { get; set; }

    public string? ConfiguredState { get; set; }

    public void Apply(CheckSettings settings) {
        References = settings.References;
        SourceRoot = settings.SourceRoot;
        IgnoredFolders = settings.IgnoredFolders;
        ProjectChecks = settings.ProjectChecks;
        ConfiguredState = settings.State;
    }

    // --state names the State/ folder. Else umpire.paths.state of the root config (default State). Null with neither.
    public void Use(string state, string bin) {
        State = state.Length > 0 ? Path.GetFullPath(state) : ConfiguredState;
    }

    // A used block shares the State/ folder of the job.
    public string StateOf(string block) => State ?? RootConfig.StateFolderOf(block, null) ?? "";

    // The run stamp: State/Stamps/run-<hash of the bin folder>.stamp. With no State/ folder, .umpire-check in the bin.
    public string RunStamp(string bin) => State is null
        ? Path.Combine(bin, RunStampName)
        : Path.Combine(new StateLayout(State).Stamps, "run-" + FileHash.OfText(Path.GetFullPath(bin)).Substring(0, 16) + StampExtension);

    // The block stamps: State/Stamps/. With no State/ folder, artifacts~/umpire-checks of the block.
    public string BlockStamps(string block) => State is null
        ? Path.Combine(block, ArtifactsFolder, ChecksFolder)
        : new StateLayout(State).Stamps;
    public string Inputs(ReportMode? mode, string skip, string block) =>
        $"{mode}|{skip}|{block}|{string.Join(";", References)}|{SourceRoot}"
        + $"|{string.Join(";", IgnoredFolders)}|{ProjectChecks}";
}
