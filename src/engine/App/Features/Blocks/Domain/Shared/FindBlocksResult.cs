namespace Blocks.Domain.Shared;

using Facts.Domain.Shared;
using Operations.Domain.Shared;

public sealed record FindBlocksResult(IReadOnlyList<Finding> Findings, BlockTree Blocks, BinIndex Bin)
    : IOperationResult {
    public IReadOnlyList<string> Projects { get; init; } = [];

    public IReadOnlyList<string> NoFacts { get; init; } = [];

    public IReadOnlyList<string> ProjectsToCheck(bool isUsed, IReadOnlyList<string> inBin) =>
        isUsed ? Projects : [.. inBin.Concat(NoFacts).Distinct(StringComparer.OrdinalIgnoreCase)];
}
