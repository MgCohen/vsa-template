namespace Blocks.Slices.FindBlocks;

using Blocks.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record FindBlocksCommand(
    string Project, string Bin, string Declared, bool IsUsed = false, string LibraryRoot = "")
    : JobOperation<FindBlocksResult> {
    public const int Group = 3;

    public static readonly string TwoEntries = OperationCode.Of(Group, 1);
    public static readonly string BadDefinition = OperationCode.Of(Group, 2);
    public static readonly string NoBlock = OperationCode.Of(Group, 3);
    public static readonly string CodeWins = OperationCode.Of(Group, 4);
    public static readonly string NoUmpirePackage = OperationCode.Of(Group, 5);
    public static readonly string NoConfigFile = OperationCode.Of(Group, 6);
    public static readonly string NewerRuntime = OperationCode.Of(Group, 7);
    public static readonly string NoDefinitionProject = OperationCode.Of(Group, 8);
}
