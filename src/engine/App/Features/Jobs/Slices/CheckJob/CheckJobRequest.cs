namespace Jobs.Slices.CheckJob;

using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public sealed record CheckJobRequest(
    string Project,
    string Bin,
    string Block = "",
    ReportMode? Mode = null,
    string Skip = "",
    bool FailFast = false,
    string References = "",
    string IgnoredFolders = "",
    bool? ProjectChecks = null,
    bool Model = false,
    string State = "",
    string Findings = "",
    string Definitions = "")
    : JobRequest<CheckJobReport>(
        Project, Bin, Block, Mode, Skip, FailFast, References, IgnoredFolders, ProjectChecks, State, Definitions) {
    public static string Name => "check";
}
