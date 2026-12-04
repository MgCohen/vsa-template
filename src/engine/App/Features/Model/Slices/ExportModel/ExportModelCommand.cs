namespace Model.Slices.ExportModel;

using LoadApp.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record ExportModelCommand(AppInput App, string State, ReportMode Mode)
    : JobOperation<ExportModelResult>, IOperationGroup {
    public static int Group => 7;
}
