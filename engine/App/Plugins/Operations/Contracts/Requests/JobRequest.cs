namespace Operations.Contracts.Requests;

using Operations.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public abstract record JobRequest<TReport>(
    string Project,
    string Bin,
    string Block = "",
    ReportMode? Mode = null,
    string Skip = "",
    bool FailFast = false,
    string References = "",
    string SourceRoot = "",
    string IgnoredFolders = "",
    bool? ProjectChecks = null,
    string State = "",
    string Snapshots = "")
    : IRequest<TReport> where TReport : JobReport {
    public string Folder => Block.Length > 0 ? Block : Project;
}
