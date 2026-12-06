namespace Model.Slices.SaveFacts;

using Facts.Domain.Shared.Compile;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record SaveFactsCommand(CompileProject Project, bool HasErrors)
    : JobOperation<SaveFactsResult>, IOperationGroup {
    public static int Group => 11;
}
