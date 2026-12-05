namespace Umpire.CheckModel;

public sealed record DefinitionData(
    int Version,
    int Name,
    int? Kernel,
    IReadOnlyList<IModifier> Modifiers,
    IReadOnlyList<DataType> Types,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<DataPart> Parts,
    IReadOnlyList<DataRule> Rules) {
    public const int CurrentVersion = 5;
    const string VersionKey = "version";

    public TypeName NameType => Types[Name].TypeName;

    public string? KernelName => Kernel is { } kernel ? Types[kernel].Name : null;

    public static bool IsCurrent(string text) =>
        JsonParser.Parse(text) is Dictionary<string, object?> fields && fields.TryGetValue(VersionKey, out var version)
        && version is long number && number == CurrentVersion;

    public string Write() => JsonWriter.Write(this);

    public static DefinitionData Read(string text) {
        var data = JsonReader.Read<DefinitionData>(text);
        return data.Version == CurrentVersion
            ? DataIndexCheck.Run(data)
            : throw new FormatException($"The definition data has the version {data.Version}. This tool reads {CurrentVersion}.");
    }
}
