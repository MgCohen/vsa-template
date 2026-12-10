namespace Umpire.Architecture;

public sealed record AnyOfTerm(IReadOnlyList<TraitTerm> Of) : TraitTerm {
    public override string Text => string.Join(" or ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    internal override string Inside(TraitTerm join) => join is not AnyOfTerm ? $"({Text})" : Text;
}
