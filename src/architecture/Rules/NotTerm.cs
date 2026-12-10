namespace Umpire.Architecture;

public sealed record NotTerm(TraitTerm Of) : TraitTerm {
    public override string Text => IsImmutable ? "immutable" : $"not {Of.Inside(this)}";

    public override bool ReadsNestedTypes => Of.ReadsNestedTypes;

    public bool IsImmutable => Of is TagTerm { Value: null } tag && tag.Type == typeof(TypeTag.Mutable);
}
