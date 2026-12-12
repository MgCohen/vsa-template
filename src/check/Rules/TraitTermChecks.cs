namespace Umpire.Architecture;

public static class TraitTermChecks {
    public static bool Fits(this TraitTerm term, IReadOnlyTagSet<TypeTag> tags) => term switch {
        TagTerm tag => tag.Value is { } value ? tags.Has(value) : tags.Any(tag.Type.IsInstanceOfType),
        AnyOfTerm any => any.Of.Any(of => of.Fits(tags)),
        AllOfTerm all => all.Of.All(of => of.Fits(tags)),
        NotTerm not => !not.Of.Fits(tags),
        _ => throw new InvalidOperationException($"The trait term {term.GetType().Name} has no test. Add it to TraitTermChecks.Fits."),
    };

    public static string Miss(this TraitTerm term, IReadOnlyTagSet<TypeTag> tags) => term switch {
        AllOfTerm { OfAClass: null } all => all.Of.First(of => !of.Fits(tags)).Miss(tags),
        NotTerm { IsImmutable: true } => $"it is not immutable ({string.Join(", ", MutableMembers(tags))} can change)",
        NotTerm not => $"it is {not.Of.Text}",
        _ => $"it is not {term.Text}",
    };

    static IReadOnlyList<string> MutableMembers(IReadOnlyTagSet<TypeTag> tags) => tags.Find<TypeTag.Mutable>()?.Members ?? [];
}
