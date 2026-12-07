namespace Model.Slices.CheckCompilation;

using Facts.Domain.Shared.Compile;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record CheckCompilationCommand(CompileProject Project, CompileStage Stage, CodeType? Type = null)
    : JobOperation<CheckCompilationResult> {
    public const int Group = 10;
}
