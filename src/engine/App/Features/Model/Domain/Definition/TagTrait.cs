namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record TagTrait(Type Type, ITag? Value) : Trait {
    public override string Text => (Value?.ToString() ?? Type.Name).ToLowerInvariant();

    public override bool ReadsNestedTypes => Type == typeof(TypeTag.Mutable);

    public static TagTrait Of<T>() where T : TypeTag => new(typeof(T), null);

    public static TagTrait Of(TypeTag value) => new(value.GetType(), value);

    public bool IsIn(IReadOnlyTagSet<TypeTag> tags) =>
        Value is { } value ? tags.Has(value) : tags.Any(Type.IsInstanceOfType);
}
