namespace Umpire.Architecture;

public sealed record TagTerm(Type Type, ITag? Value) : TraitTerm {
    public override string Text => (Value?.ToString() ?? Type.Name).ToLowerInvariant();

    public override bool ReadsNestedTypes => Type == typeof(TypeTag.Mutable);

    public static TagTerm Of<T>() where T : TypeTag => new(typeof(T), null);

    public static TagTerm Of(TypeTag value) => new(value.GetType(), value);
}
