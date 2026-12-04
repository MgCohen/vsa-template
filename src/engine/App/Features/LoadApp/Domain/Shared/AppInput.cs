namespace LoadApp.Domain.Shared;

using Blocks.Domain.Shared;
using Operations.Domain.Shared;
using Umpire.Architecture;

public sealed record AppInput(
    Definition Definition, BlockTree Blocks, IReadOnlyList<string> Dlls) : IOperationResult {
    public IReadOnlyList<Finding> Findings { get; init; } = [];

    public IReadOnlyList<string> Projects { get; init; } = [];
}
