namespace Umpire.Architecture;

public sealed class From : Chain<From> {
    readonly RuleBook book;

    internal From(Type concept, UseTags tags, RuleBook book) {
        this.book = book;
        Begin(concept, tags);
    }

    public Rule Uses<T>(UseTags tags = default) where T : Concept => Start(typeof(T), Permission.Allow, tags);

    public Rule Denies<T>(UseTags tags = default) where T : Concept => Start(typeof(T), Permission.Deny, tags);

    public Count Has<T>(Depth? depth = null) where T : Concept {
        var count = new Count(Subjects(), typeof(T), depth);
        book.Statements.Add(count);
        return count;
    }

    public Count HasTypes<T>() {
        var count = new Count(Subjects(), typeof(T), null, types: true);
        book.Statements.Add(count);
        return count;
    }

    public TraitRule Are(Trait condition) {
        var rule = new TraitRule(Subjects(), condition);
        book.Statements.Add(rule);
        return rule;
    }

    public TraitRule Are<T>() where T : Trait, new() => Are(new T());

    Rule Start(Type to, Permission permission, UseTags tags) {
        var rule = new Rule { Permission = permission, From = Subjects() };
        rule.Begin(to, tags);
        book.Statements.Add(rule);
        return rule;
    }

    List<Entry> Subjects() => book.InScope(Entries);
}
