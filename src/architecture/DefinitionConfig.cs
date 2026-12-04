namespace Umpire.Architecture;

public sealed class DefinitionConfig {
    public PartOptions Defaults { get; } = new();
    public Roots Roots { get; } = new();
    public List<FolderAlias> FolderAliases { get; } = [];
}
