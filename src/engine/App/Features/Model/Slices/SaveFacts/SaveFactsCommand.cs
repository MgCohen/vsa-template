namespace Model.Slices.SaveFacts;

using Facts.Domain.Shared.Compile;
using Operations.Commands;

public sealed record SaveFactsCommand(CompileProject Project, bool HasErrors)
    : JobOperation<SaveFactsResult> {
    public const int Group = 11;
}
