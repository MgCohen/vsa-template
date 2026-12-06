namespace Umpire.CheckModel;

public sealed record Trait(TraitKind Kind, IReadOnlyList<Trait> Of) {
    const string And = "and";
    const string Or = "or";
    const string NotWord = "not";

    static readonly Dictionary<string, TraitKind> plain = Enum.GetValues(typeof(TraitKind)).Cast<TraitKind>()
        .Where(kind => kind is not (TraitKind.AnyOf or TraitKind.AllOf or TraitKind.Not))
        .ToDictionary(kind => kind.ToString().ToLowerInvariant(), StringComparer.Ordinal);

    public string Text => Kind switch {
        TraitKind.AnyOf => string.Join($" {Or} ", Of.Select(t => t.Inside(Kind))),
        TraitKind.AllOf => string.Join($" {And} ", Of.Select(t => t.Inside(Kind))),
        TraitKind.Not => $"{NotWord} {Of[0].Inside(Kind)}",
        _ => Kind.ToString().ToLowerInvariant(),
    };

    public bool ReadsNestedTypes => Kind == TraitKind.Immutable || Of.Count > 0 && Of.All(t => t.ReadsNestedTypes);

    public static Trait Parse(string text) {
        var words = new Words(text);
        var trait = Join(words);
        return words.Next is null ? trait : throw new FormatException($"\"{text}\" has more words after \"{trait.Text}\".");
    }

    public override string ToString() => Text;

    string Inside(TraitKind join) => Kind is TraitKind.AnyOf or TraitKind.AllOf && Kind != join ? $"({Text})" : Text;

    static Trait Join(Words words) {
        var first = One(words);
        var join = words.Next;
        if (join is not (And or Or)) {
            return first;
        }
        var all = new List<Trait> { first };
        while (words.Next is And or Or) {
            if (words.Take() != join) {
                throw new FormatException($"\"{words.Text}\" mixes \"{And}\" and \"{Or}\". Put one of them in brackets.");
            }
            all.Add(One(words));
        }
        return new Trait(join == And ? TraitKind.AllOf : TraitKind.AnyOf, all);
    }

    static Trait One(Words words) {
        var word = words.Take() ?? throw new FormatException($"\"{words.Text}\" ends before a trait.");
        if (word == NotWord) {
            return new Trait(TraitKind.Not, [One(words)]);
        }
        if (word == "(") {
            var inside = Join(words);
            return words.Take() == ")"
                ? inside
                : throw new FormatException($"\"{words.Text}\" has no \")\" after \"{inside.Text}\".");
        }
        return plain.TryGetValue(word, out var kind)
            ? new Trait(kind, [])
            : throw new FormatException($"\"{word}\" in \"{words.Text}\" is not a trait.");
    }

    sealed class Words(string text) {
        readonly string[] all = text.Replace("(", " ( ").Replace(")", " ) ")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        int at;

        public string Text => text;

        public string? Next => at < all.Length ? all[at] : null;

        public string? Take() => at < all.Length ? all[at++] : null;
    }
}
