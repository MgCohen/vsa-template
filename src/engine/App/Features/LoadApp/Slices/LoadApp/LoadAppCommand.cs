using Blocks.Domain.Shared;
using Facts.Domain.Shared;
using LoadApp.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

namespace LoadApp.Slices.LoadApp;

public sealed record LoadAppCommand(BlockTree Blocks, BinIndex Bin, string Skip, bool IsUsed = false)
    : JobOperation<AppInput> {
    public const int Group = 5;

    public static readonly string NoAppAssembly = OperationCode.Of(Group, 1);
    public static readonly string NoAppClass = OperationCode.Of(Group, 2);
    public static readonly string ManyAppClasses = OperationCode.Of(Group, 3);
    public static readonly string NoPackedConstructor = OperationCode.Of(Group, 5);
    public static readonly string ManyKernels = OperationCode.Of(Group, 6);
    public static readonly string OtherKernel = OperationCode.Of(Group, 7);
    public static readonly string ManyDefinitions = OperationCode.Of(Group, 8);
    public static readonly string NoDefinition = OperationCode.Of(Group, 9);
    public static readonly string MissingAssembly = OperationCode.Of(Group, 10);
    public static readonly string IgnoredDefinition = OperationCode.Of(Group, 11);
    public static readonly string EmptyDefinitionFolder = OperationCode.Of(Group, 12);
    public static readonly string UnloadedDefinition = OperationCode.Of(Group, 13);
    public static readonly string LeftOut = OperationCode.Of(Group, 14);
}
