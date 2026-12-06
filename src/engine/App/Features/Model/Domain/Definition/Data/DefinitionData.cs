namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record DefinitionData(
    int Version,
    int Name,
    int? Kernel,
    IReadOnlyTagSet<DataTag> Tags,
    IReadOnlyList<DataType> Types,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<DataPart> Parts,
    IReadOnlyList<DataRule> Rules) {
    public const int CurrentVersion = 7;

    public TypeName NameType => Types[Name].TypeName;

    public string? KernelName => Kernel is { } kernel ? Types[kernel].Name : null;

    public static DefinitionData Checked(DefinitionData data) => data.Version == CurrentVersion
        ? DataIndexCheck.Run(data)
        : throw new FormatException(VersionText(data.Version));

    public static string VersionText(int version) =>
        $"The definition data has the version {version}. This tool reads {CurrentVersion}.";
}
