namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public sealed class Decisions {
    const string SameConcept = "same concept";

    readonly Selector selector;
    readonly Dictionary<long, List<UsePair>> pairs = [];

    public Decisions(Selector selector, IReadOnlyList<Part> parts, IReadOnlyList<LoadedRule<UseVerb>> rules) {
        this.selector = selector;
        foreach (var from in parts) {
            foreach (var to in parts.Where(t => t.Concept == from.Concept && t.Options.UseSameConcept)) {
                var (same, other) = Boundaries(from, to, ([], []), null, []);
                Add(from, to, new UsePair(SameConcept, Permission.Allow, to.Options.Access, same, other));
            }
        }
        foreach (var rule in rules) {
            Add(rule);
        }
    }

    public Decision Of(
        Part from, IReadOnlyDictionary<string, string> fromValues, Part to, IReadOnlyDictionary<string, string> toValues) {
        var acting = pairs.TryGetValue(Key(from.Position, to.Position), out var list)
            ? list.LastOrDefault(pair => Holds(pair, fromValues, toValues))
            : null;
        return new Decision(acting?.Rule, acting?.Permission, acting?.Access, to.Options.DefaultPermission);
    }

    static long Key(int from, int to) => ((long)from << 32) | (uint)to;

    static string? Value(IReadOnlyDictionary<string, string> values, Part group) =>
        values.TryGetValue(group.Name, out var value) ? value : null;

    static bool Holds(UsePair pair, IReadOnlyDictionary<string, string> from, IReadOnlyDictionary<string, string> to) =>
        pair.Same.All(g => Value(from, g) is { } value && value == Value(to, g))
        && pair.Other.All(g => Value(from, g) is { } value && Value(to, g) is { } other && value != other);

    static (IReadOnlyList<Part> Same, IReadOnlyList<Part> Other) AndSame((IReadOnlyList<Part> Same, IReadOnlyList<Part> Other) condition, Part group) =>
        condition.Same.Contains(group) ? condition : ([.. condition.Same, group], condition.Other);

    void Add(LoadedRule<UseVerb> rule) {
        var permission = rule.Verb.Permission;
        var entries = rule.Verb.Selection.Entries;
        var targets = rule.Targets!.Entries;
        for (var i = 0; i < targets.Count; i++) {
            var options = ModifierOptions.Read(entries[i].Modifiers);
            foreach (var source in rule.Subjects.Parts) {
                foreach (var target in targets[i].Parts) {
                    if (Condition(source, target, targets[i].PairFilters) is not { } condition) {
                        continue;
                    }
                    if (permission == Permission.Allow) {
                        condition = Boundaries(source, target, condition, options.Boundary, targets[i].PairFilters);
                    }
                    var access = options.Access is { } own ? own == Api.Access.Internal ? Access.Internal : Access.Public : target.Options.Access;
                    Add(source, target, new UsePair(rule.Text, permission, access, condition.Same, condition.Other));
                }
            }
        }
    }

    void Add(Part from, Part to, UsePair pair) {
        var key = Key(from.Position, to.Position);
        if (!pairs.TryGetValue(key, out var list)) {
            list = [];
            pairs.Add(key, list);
        }
        list.Add(pair);
    }

    (IReadOnlyList<Part> Same, IReadOnlyList<Part> Other)? Condition(Part from, Part to, IReadOnlyList<IPairFilter> filters) {
        (IReadOnlyList<Part> Same, IReadOnlyList<Part> Other) condition = ([], []);
        foreach (var filter in filters.OfType<InFilter>()) {
            var concept = selector.Type(filter.Concept);
            var group = to.Groups.FirstOrDefault(g => selector.Is(g, concept));
            if (group is null || !(filter.IsOther ? group.Parent!.Holds(from) : group.Holds(from))) {
                return null;
            }
            condition = filter.IsOther
                ? (group.Ancestry.Skip(1).Where(a => a.IsGroup).Reverse().Aggregate(condition, AndSame).Same, [.. condition.Other, group])
                : AndSame(condition, group);
        }
        return condition;
    }

    (IReadOnlyList<Part> Same, IReadOnlyList<Part> Other) Boundaries(
        Part from, Part to, (IReadOnlyList<Part> Same, IReadOnlyList<Part> Other) condition, Api.Boundary? boundary,
        IReadOnlyList<IPairFilter> filters) {
        if (boundary == Api.Boundary.Open) {
            return condition;
        }
        foreach (var group in to.Groups.Reverse()) {
            if (filters.OfType<InFilter>().Any(f => f.IsOther && selector.Is(group, selector.Type(f.Concept)))) {
                break;
            }
            if (group.Options.Boundary == Boundary.Closed && from.Groups.Contains(group)) {
                condition = AndSame(condition, group);
            }
        }
        return condition;
    }

    sealed record UsePair(string Rule, Permission Permission, Access Access, IReadOnlyList<Part> Same, IReadOnlyList<Part> Other);
}
