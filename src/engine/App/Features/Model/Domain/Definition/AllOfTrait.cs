namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record AllOfTrait(IReadOnlyList<Trait> Of) : Trait {
    public override string Text => OfAClass is { } kind
        ? kind.Text
        : string.Join(" and ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    public TagTrait? OfAClass => Of.Count == 2 && Of[0] is TagTrait { Value: null } kind
        && (kind.Type == typeof(TypeTag.Abstract) || kind.Type == typeof(TypeTag.Sealed))
        && Of[1] is TagTrait { Value: var value } && Equals(value, TypeTag.Kind.Class)
            ? kind
            : null;

    internal override string Inside(Trait join) => OfAClass is null && join is not AllOfTrait ? $"({Text})" : Text;
}
