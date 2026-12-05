namespace Umpire.Architecture;

public sealed class RuleBook {
    internal readonly List<IStatement> Statements;
    readonly Part block;

    internal RuleBook(Part block) : this(block, null, [], []) { }

    RuleBook(Part block, Type? scope, IReadOnlyList<Type> under, List<IStatement> statements) {
        this.block = block;
        Scope = scope;
        Under = under;
        Statements = statements;
    }

    internal Type? Scope { get; }
    internal IReadOnlyList<Type> Under { get; }
    internal IReadOnlyList<Rule> Rules => [.. Statements.OfType<Rule>()];
    internal IReadOnlyList<Count> Counts => [.. Statements.OfType<Count>()];
    internal IReadOnlyList<TraitRule> Traits => [.. Statements.OfType<TraitRule>()];
    internal IReadOnlyList<PlaceLimit> Places => [.. Statements.OfType<PlaceLimit>()];

    internal RuleBook Of(Type concept) => Of(concept, []);

    internal RuleBook Of(Type concept, IReadOnlyList<Type> under) => new(block, concept, under, Statements);

    internal List<Entry> InScope(List<Entry> entries, string call = "For") {
        if (Scope is { } concept) {
            var under = new Filter(FilterKind.Under, concept);
            if (entries.FirstOrDefault(e => e.Filters.Contains(new Filter(FilterKind.Outside, concept))) is { } outside) {
                var scope = Concept.Display(concept);
                throw new InvalidOperationException(
                    $"Rules of {scope}: {outside} has Outside<{scope}>(), but a concept rule has an implicit Under<{scope}>(), so it matches no part. "
                    + "Move the rule to the Rules of the definition.");
            }
            foreach (var entry in entries.Where(e => e.Target != concept && !e.Filters.Contains(under))) {
                RefuseOutOfScope(entry.Target, call);
                entry.Filters.Add(under);
                entry.Filters.AddRange(Under.Select(type => new Filter(FilterKind.Under, type)).Where(filter => !entry.Filters.Contains(filter)));
            }
        }
        return entries;
    }

    internal void RefuseOutOfScope(Type subject, string call = "For") {
        if (Scope is not { } concept || subject == concept || block.Walk().Any(p => p.Is(subject) && p.Under(concept))) {
            return;
        }
        var scope = Concept.Display(concept);
        throw new InvalidOperationException(
            $"Rules of {scope}: {call}<{Concept.Display(subject)}>() names no part under {scope}. "
            + $"A concept rule has an implicit Under<{scope}>(). "
            + $"Move the rule to the Rules of the definition, or name a part of {scope}.");
    }

    public From For<T>(UseTags tags = default) where T : Concept {
        if (typeof(External).IsAssignableFrom(typeof(T))) {
            throw new InvalidOperationException(
                $"Rules: For<{Concept.Display(typeof(T))}>(): {Concept.Display(typeof(T))} is an External. An External is only the target of a rule, "
                + $"never its subject, because the engine does not check the code of a DLL. Use it as a target, for example Uses<{Concept.Display(typeof(T))}>().");
        }
        if (!block.Walk().Any(p => p.Is(typeof(T)))) {
            throw new InvalidOperationException(
                $"Rules: For<{Concept.Display(typeof(T))}>() names a concept that the definition does not have. Add it in Define, or remove the rule.");
        }
        return new From(typeof(T), tags, this);
    }

    public TypeRules Type<T>() => new(typeof(T), this);
}
