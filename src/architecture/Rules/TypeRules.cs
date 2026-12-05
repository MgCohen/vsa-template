namespace Umpire.Architecture;

public sealed class TypeRules {
    readonly Type type;
    readonly RuleBook book;

    internal TypeRules(Type type, RuleBook book) {
        this.type = type;
        this.book = book;
    }

    public PlaceLimit OnlyIn<T>(UseTags tags = default) where T : Concept {
        var limit = new PlaceLimit(type, typeof(T), tags, book);
        book.Statements.Add(limit);
        return limit;
    }
}
