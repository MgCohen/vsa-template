namespace Operations.Contracts.Requests;

using Operations.Domain.Shared;
using Umpire.Messages.Contracts;

public abstract record JobRequest<TReport>(
    string Project,
    string Bin,
    string Block = "",
    ReportMode? Mode = null,
    string Skip = "",
    bool FailFast = false,
    string References = "",
    string IgnoredFolders = "",
    bool? ProjectChecks = null,
    string State = "",
    string LibraryRoot = "",
    string Definitions = "")
    : IRequest<TReport> where TReport : JobReport {
    public string Folder => Block.Length > 0 ? Block : Project;
}
