namespace Model.Slices.CheckCompilation;

using Facts.Domain.Shared.Compile;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record CheckCompilationCommand(CompileProject Project, CompileStage Stage, CodeType? Type = null, bool HasErrors = false)
    : JobOperation<CheckCompilationResult>, IOperationGroup {
    public static int Group => 10;
}
