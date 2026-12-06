namespace Umpire.CheckModel;

using Umpire.Vsa.Domain;

public sealed class DefinitionEntry : Entity<string> {
    public DefinitionEntry(string id, DefinitionData data) {
        Id = id;
        Data = data;
    }

    public DefinitionData Data { get; }

    public static DefinitionEntry Of(DefinitionData data) => new(data.NameType.FullName, data);
}
