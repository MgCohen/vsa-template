namespace Operations.Infrastructure;

using Operations.Domain.Shared;
using Umpire.Messages.Contracts;

public sealed class OperationLog {
    readonly List<Finding> findings = [];

    public IReadOnlyList<Finding> Findings => findings;

    public void Add(IEnumerable<Finding> added) => findings.AddRange(added);

    // Gives the block to each run finding with no block since the count, so a replay of the block gives it back.
    public void SetBlockSince(int count, string block) {
        for (var i = count; i < findings.Count; i++) {
            if (findings[i] is { Kind: FindingKind.Run, Block: null } finding) {
                findings[i] = finding with { Block = block };
            }
        }
    }

    public bool OnlyInfoSince(int count) => findings.Skip(count).All(f => f.Severity == FindingSeverity.Info);

    public Result<TResult> Skip<TOperation, TResult>() where TOperation : IJobOperation {
        var skipped = new Error(
            RunCodes.Skipped, $"{OperationNames.Of(typeof(TOperation))} skipped, because an earlier operation failed.");
        findings.Add(new Finding(skipped.Code, FindingSeverity.Info, skipped.Message));
        return skipped;
    }
}
