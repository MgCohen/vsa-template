namespace Jobs.Slices.BuildJob;

using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Umpire.Messages.Contracts;

// Project is optional: Unity runs the job with only --bin and --block (T6). Bin has a default only because a C# optional
// value cannot come before a required one; the job fails with no bin. Findings: the path of the findings file, else
// findings.sarif in Bin.
public sealed record BuildJobRequest(
    string Project = "",
    string Bin = "",
    string Block = "",
    ReportMode? Mode = null,
    string Skip = "",
    bool FailFast = false,
    string References = "",
    string IgnoredFolders = "",
    bool? ProjectChecks = null,
    string State = "",
    string Findings = "",
    string LibraryRoot = "",
    string Definitions = "")
    : JobRequest<BuildJobReport>(
        Project, Bin, Block, Mode, Skip, FailFast, References, IgnoredFolders, ProjectChecks, State, LibraryRoot,
        Definitions) {
    public static string Name => "build";
}
