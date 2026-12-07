namespace LoadApp.Slices.LoadApp;

using Operations.Domain.Shared;

public static class LoadAppCodes {
    public static readonly string NoAppAssembly = OperationCode.Of(LoadAppCommand.Group, 1);
    public static readonly string NoAppClass = OperationCode.Of(LoadAppCommand.Group, 2);
    public static readonly string ManyAppClasses = OperationCode.Of(LoadAppCommand.Group, 3);
    public static readonly string NoPackedConstructor = OperationCode.Of(LoadAppCommand.Group, 5);
    public static readonly string ManyKernels = OperationCode.Of(LoadAppCommand.Group, 6);
    public static readonly string OtherKernel = OperationCode.Of(LoadAppCommand.Group, 7);
    public static readonly string ManyDefinitions = OperationCode.Of(LoadAppCommand.Group, 8);
    public static readonly string NoDefinition = OperationCode.Of(LoadAppCommand.Group, 9);
    public static readonly string MissingAssembly = OperationCode.Of(LoadAppCommand.Group, 10);
    public static readonly string IgnoredDefinition = OperationCode.Of(LoadAppCommand.Group, 11);
    public static readonly string EmptyDefinitionFolder = OperationCode.Of(LoadAppCommand.Group, 12);
    public static readonly string UnloadedDefinition = OperationCode.Of(LoadAppCommand.Group, 13);
}
