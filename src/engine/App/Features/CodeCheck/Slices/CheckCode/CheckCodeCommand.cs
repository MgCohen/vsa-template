namespace CodeCheck.Slices.CheckCode;

using Facts.Domain.Shared.Compile;
using Operations.Commands;

public sealed record CheckCodeCommand(CompileProject Project, CompileStage Stage, CodeFile? File = null, CodeType? Type = null)
    : JobOperation<CheckCodeResult> {
    public const int Group = 9;
}
