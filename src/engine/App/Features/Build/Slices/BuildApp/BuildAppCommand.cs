namespace Build.Slices.BuildApp;

using Build.Domain.Shared;
using Operations.Contracts.Commands;

public sealed record BuildAppCommand(string Project, string Bin)
    : JobOperation<BuildAppResult> {
    public const int Group = 1;
}
