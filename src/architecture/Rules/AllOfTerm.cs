namespace Umpire.Architecture;

public sealed record AllOfTerm(IReadOnlyList<TraitTerm> Of) : TraitTerm {
    public override string Text => OfAClass is { } kind
        ? kind.Text
        : string.Join(" and ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    public TagTerm? OfAClass => Of.Count == 2 && Of[0] is TagTerm { Value: null } kind
        && (kind.Type == typeof(TypeTag.Abstract) || kind.Type == typeof(TypeTag.Sealed))
        && Of[1] is TagTerm { Value: var value } && Equals(value, TypeTag.Kind.Class)
            ? kind
            : null;

    public static AllOfTerm ClassWith<T>() where T : TypeTag => new([TagTerm.Of<T>(), TagTerm.Of(TypeTag.Kind.Class)]);

    internal override string Inside(TraitTerm join) => OfAClass is null && join is not AllOfTerm ? $"({Text})" : Text;
}
