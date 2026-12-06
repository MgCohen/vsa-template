namespace Umpire.CheckModel;

using Umpire.Architecture;

public abstract record Trait {
    public abstract string Text { get; }

    public virtual bool ReadsNestedTypes => false;

    public sealed override string ToString() => Text;

    internal virtual string Inside(Trait join) => Text;
}

public sealed record TagTrait(Type Type, ITag? Value) : Trait {
    public override string Text => (Value?.ToString() ?? Type.Name).ToLowerInvariant();

    public override bool ReadsNestedTypes => Type == typeof(TypeTag.Mutable);

    public static TagTrait Of<T>() where T : TypeTag => new(typeof(T), null);

    public static TagTrait Of(TypeTag value) => new(value.GetType(), value);

    public bool IsIn(IReadOnlyTagSet<TypeTag> tags) => Value is { } value ? tags.Has(value) : tags.Any(Type.IsInstanceOfType);
}

public sealed record AllOfTrait(IReadOnlyList<Trait> Of) : Trait {
    public override string Text => OfAClass is { } kind
        ? kind.Text
        : string.Join(" and ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    public TagTrait? OfAClass => Of.Count == 2 && Of[0] is TagTrait { Value: null } kind
        && Of[1] is TagTrait { Value: var value } && Equals(value, TypeTag.Kind.Class)
            ? kind
            : null;

    internal override string Inside(Trait join) => OfAClass is null && join is not AllOfTrait ? $"({Text})" : Text;
}

public sealed record AnyOfTrait(IReadOnlyList<Trait> Of) : Trait {
    public override string Text => string.Join(" or ", Of.Select(t => t.Inside(this)));

    public override bool ReadsNestedTypes => Of.All(t => t.ReadsNestedTypes);

    internal override string Inside(Trait join) => join is not AnyOfTrait ? $"({Text})" : Text;
}

public sealed record NotTrait(Trait Of) : Trait {
    public override string Text => IsImmutable ? "immutable" : $"not {Of.Inside(this)}";

    public override bool ReadsNestedTypes => Of.ReadsNestedTypes;

    public bool IsImmutable => Of is TagTrait { Value: null } tag && tag.Type == typeof(TypeTag.Mutable);
}
