namespace Umpire.Architecture;

public abstract record Trait {
    public static Trait Static => new Traits.Static();
    public static Trait Abstract => new Traits.Abstract();
    public static Trait Sealed => new Traits.Sealed();
    public static Trait Record => new Traits.Record();
    public static Trait Struct => new Traits.Struct();
    public static Trait Interface => new Traits.Interface();
    public static Trait Enum => new Traits.Enum();
    public static Trait Delegate => new Traits.Delegate();
    public static Trait Immutable => new Traits.Immutable();

    internal abstract string Text { get; }

    internal virtual bool ReadsNestedTypes => false;

    internal abstract bool Fits(IReadOnlyTagSet<TypeTag> tags);

    internal virtual string Miss(IReadOnlyTagSet<TypeTag> tags) => $"it is not {Text}";

    public sealed override string ToString() => Text;

    public static Trait operator |(Trait left, Trait right) => new AnyOf(left, right);

    public static Trait operator &(Trait left, Trait right) => new AllOf(left, right);

    public static Trait operator !(Trait trait) => new Not(trait);

    internal string Inside<TJoin>() where TJoin : Trait => this is AnyOf or AllOf && this is not TJoin ? $"({Text})" : Text;
}

internal sealed record AnyOf(Trait Left, Trait Right) : Trait {
    internal override string Text => $"{Left.Inside<AnyOf>()} or {Right.Inside<AnyOf>()}";

    internal override bool ReadsNestedTypes => Left.ReadsNestedTypes && Right.ReadsNestedTypes;

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => Left.Fits(tags) || Right.Fits(tags);
}

internal sealed record AllOf(Trait Left, Trait Right) : Trait {
    internal override string Text => $"{Left.Inside<AllOf>()} and {Right.Inside<AllOf>()}";

    internal override bool ReadsNestedTypes => Left.ReadsNestedTypes && Right.ReadsNestedTypes;

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => Left.Fits(tags) && Right.Fits(tags);

    internal override string Miss(IReadOnlyTagSet<TypeTag> tags) => Left.Fits(tags) ? Right.Miss(tags) : Left.Miss(tags);
}

internal sealed record Not(Trait Trait) : Trait {
    internal override string Text => $"not {Trait.Inside<Not>()}";

    internal override bool ReadsNestedTypes => Trait.ReadsNestedTypes;

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => !Trait.Fits(tags);

    internal override string Miss(IReadOnlyTagSet<TypeTag> tags) => $"it is {Trait.Text}";
}
