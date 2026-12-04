namespace Umpire.CheckModel;

public sealed record DataType(string Name, string Assembly, IReadOnlyList<IModifier> Modifiers) {
    public TypeName TypeName => new(Name, Assembly);
}
