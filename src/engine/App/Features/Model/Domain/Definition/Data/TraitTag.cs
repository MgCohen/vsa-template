namespace Umpire.CheckModel;

public sealed record TraitTag(string Type, IReadOnlyList<ITraitTag> Of) : ITraitTag {
    public const string AnyOf = "anyOf";
    public const string AllOf = "allOf";
    public const string Not = "not";

    public static readonly IReadOnlyList<string> Words = [
        "static", "abstract", "sealed", "record", "struct", "interface", "enum", "delegate", "immutable", AnyOf, AllOf, Not,
    ];

    public static TraitTag From(Trait trait) => new(Words[(int)trait.Kind], [.. trait.Of.Select(From)]);

    public Trait ToTrait() => new((TraitKind)Words.ToList().IndexOf(Type), [.. Of.OfType<TraitTag>().Select(t => t.ToTrait())]);
}
