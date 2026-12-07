namespace Build.Slices.BuildApp;

using Build.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record BuildAppCommand(string Project, string Bin)
    : JobOperation<BuildAppResult> {
    public const int Group = 1;

    public static readonly string Failed = OperationCode.Of(Group, 1);
}
