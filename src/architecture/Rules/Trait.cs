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

    internal abstract TraitTerm Terms { get; }

    public sealed override string ToString() => Terms.Text;

    public static Trait operator |(Trait left, Trait right) => new AnyOf(left, right);

    public static Trait operator &(Trait left, Trait right) => new AllOf(left, right);

    public static Trait operator !(Trait trait) => new Not(trait);
}

internal sealed record AnyOf(Trait Left, Trait Right) : Trait {
    internal override TraitTerm Terms => new AnyOfTerm([Left.Terms, Right.Terms]);
}

internal sealed record AllOf(Trait Left, Trait Right) : Trait {
    internal override TraitTerm Terms => new AllOfTerm([Left.Terms, Right.Terms]);
}

internal sealed record Not(Trait Trait) : Trait {
    internal override TraitTerm Terms => new NotTerm(Trait.Terms);
}
