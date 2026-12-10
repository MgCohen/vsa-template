namespace Umpire.Architecture;

public abstract record TraitTerm {
    public abstract string Text { get; }

    public virtual bool ReadsNestedTypes => false;

    public sealed override string ToString() => Text;

    public bool Fits(IReadOnlyTagSet<TypeTag> tags) => this switch {
        TagTerm tag => tag.Value is { } value ? tags.Has(value) : tags.Any(tag.Type.IsInstanceOfType),
        AnyOfTerm any => any.Of.Any(term => term.Fits(tags)),
        AllOfTerm all => all.Of.All(term => term.Fits(tags)),
        NotTerm not => !not.Of.Fits(tags),
        _ => throw new InvalidOperationException($"The trait term {GetType().Name} has no test. Add it to TraitTerm.Fits."),
    };

    public string Miss(IReadOnlyTagSet<TypeTag> tags) => this switch {
        AllOfTerm { OfAClass: null } all => all.Of.First(term => !term.Fits(tags)).Miss(tags),
        NotTerm { IsImmutable: true } => $"it is not immutable ({string.Join(", ", MutableMembers(tags))} can change)",
        NotTerm not => $"it is {not.Of.Text}",
        _ => $"it is not {Text}",
    };

    internal virtual string Inside(TraitTerm join) => Text;

    static IReadOnlyList<string> MutableMembers(IReadOnlyTagSet<TypeTag> tags) => tags.Find<TypeTag.Mutable>()?.Members ?? [];
}
