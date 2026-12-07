namespace Model.Slices.ExportModel;

using LoadApp.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record ExportModelCommand(AppInput App, string State, ReportMode Mode)
    : JobOperation<ExportModelResult> {
    public const int Group = 7;
}
