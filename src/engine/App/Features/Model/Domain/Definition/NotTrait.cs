namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record NotTrait(Trait Of) : Trait {
    public override string Text => IsImmutable ? "immutable" : $"not {Of.Inside(this)}";

    public override bool ReadsNestedTypes => Of.ReadsNestedTypes;

    public bool IsImmutable => Of is TagTrait { Value: null } tag && tag.Type == typeof(TypeTag.Mutable);
}
