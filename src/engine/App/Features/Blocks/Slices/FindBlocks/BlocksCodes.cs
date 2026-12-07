namespace Blocks.Slices.FindBlocks;

using Operations.Domain.Shared;

public static class BlocksCodes {
    public static readonly string TwoEntries = OperationCode.Of(FindBlocksCommand.Group, 1);
    public static readonly string BadDefinition = OperationCode.Of(FindBlocksCommand.Group, 2);
    public static readonly string NoBlock = OperationCode.Of(FindBlocksCommand.Group, 3);
    public static readonly string CodeWins = OperationCode.Of(FindBlocksCommand.Group, 4);
    public static readonly string NoUmpirePackage = OperationCode.Of(FindBlocksCommand.Group, 5);
    public static readonly string NoConfigFile = OperationCode.Of(FindBlocksCommand.Group, 6);
    public static readonly string NewerRuntime = OperationCode.Of(FindBlocksCommand.Group, 7);
    public static readonly string NoDefinitionProject = OperationCode.Of(FindBlocksCommand.Group, 8);
}
