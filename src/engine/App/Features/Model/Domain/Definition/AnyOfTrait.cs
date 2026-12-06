namespace Umpire.CheckModel;

public sealed record AnyOfTrait(IReadOnlyList<Trait> Of) : Trait {
    public override string Text => string.Join(" or ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    internal override string Inside(Trait join) => join is not AnyOfTrait ? $"({Text})" : Text;
}
