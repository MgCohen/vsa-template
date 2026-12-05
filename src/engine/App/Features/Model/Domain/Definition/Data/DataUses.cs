namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

sealed class DataUses {
    readonly IReadOnlyList<DataNode> nodes;

    public DataUses(IReadOnlyList<DataNode> nodes) {
        this.nodes = nodes;
    }

    public static bool PassesFilters(DataNode node, RuleEntry entry) => entry.Filters.All(f => f.Kind == FilterKind.Outside ? !node.Under(f.Concept) : node.Under(f.Concept));

    public UseRule? SameConcept() {
        var pairs = new List<UsePair>();
        foreach (var from in nodes) {
            foreach (var to in nodes.Where(t => t.Concept == from.Concept && t.Options.UseSameConcept == true)) {
                pairs.Add(Pair(from, to, Boundaries(from, to, PairCondition.Always, null), to.Options.Access!.Value));
            }
        }
        return pairs.Count == 0 ? null : new UseRule(true, [], Permission.Allow, [], pairs);
    }

    public UseRule Rule(IReadOnlyList<RuleEntry> from, Permission permission, IReadOnlyList<RuleEntry> to) {
        var fromNodes = from.SelectMany(e => Branch(e).Where(p => PassesFilters(p, e))).Distinct().ToList();
        var pairs = new List<UsePair>();
        foreach (var entry in to) {
            foreach (var source in fromNodes) {
                foreach (var target in Branch(entry)) {
                    if (ConditionOf(source, target, entry) is not { } condition) {
                        continue;
                    }
                    if (permission == Permission.Allow) {
                        condition = Boundaries(source, target, condition, entry);
                    }
                    var access = entry.Access is { } own ? ApiAccess(own) : target.Options.Access!.Value;
                    pairs.Add(Pair(source, target, condition, access));
                }
            }
        }
        return new UseRule(false, from, permission, to, pairs);
    }

    static UsePair Pair(DataNode from, DataNode to, PairCondition condition, Api.Access access) => new(
        from.Position, to.Position, access == Api.Access.Internal ? Access.Internal : Access.Public,
        [.. condition.Same.Select(g => g.Position)], [.. condition.Other.Select(g => g.Position)]);

    static Api.Access ApiAccess(Access access) => access == Access.Internal ? Api.Access.Internal : Api.Access.Public;

    static IEnumerable<DataNode> Expand(DataNode node, Api.Depth depth) => depth == Api.Depth.Self ? [node] : node.Walk();

    static PairCondition? ConditionOf(DataNode from, DataNode to, RuleEntry entry) {
        var condition = PairCondition.Always;
        foreach (var filter in entry.Filters) {
            switch (filter.Kind) {
                case FilterKind.Under:
                    if (!to.Under(filter.Concept)) {
                        return null;
                    }
                    break;
                case FilterKind.Outside:
                    if (to.Under(filter.Concept)) {
                        return null;
                    }
                    break;
                case FilterKind.InSame:
                    var own = to.Groups.FirstOrDefault(g => g.Is(filter.Concept));
                    if (own is null || !own.Holds(from)) {
                        return null;
                    }
                    condition = condition.AndSame(own);
                    break;
                case FilterKind.InOther:
                    var other = to.Groups.FirstOrDefault(g => g.Is(filter.Concept));
                    if (other is null || !other.Parent!.Holds(from)) {
                        return null;
                    }
                    condition = other.Ancestors().Where(a => a.IsGroup).Reverse()
                        .Aggregate(condition, (current, group) => current.AndSame(group)).AndOther(other);
                    break;
            }
        }
        return condition;
    }

    IEnumerable<DataNode> Branch(RuleEntry entry) => nodes.Where(p => p.Is(entry.Concept))
        .SelectMany(p => Expand(p, entry.Depth is { } depth ? ApiDepth(depth) : p.Options.Depth!.Value)).Distinct();

    static Api.Depth ApiDepth(Depth depth) => depth == Depth.Self ? Api.Depth.Self : Api.Depth.WithChildren;

    static PairCondition Boundaries(DataNode from, DataNode to, PairCondition condition, RuleEntry? entry) {
        if (entry?.Boundary == Boundary.Open) {
            return condition;
        }
        foreach (var group in to.Groups.Reverse()) {
            if (entry?.Filters.Any(f => f.Kind == FilterKind.InOther && group.Is(f.Concept)) == true) {
                break;
            }
            if (group.Options.Boundary == Api.Boundary.Closed && from.Groups.Contains(group)) {
                condition = condition.AndSame(group);
            }
        }
        return condition;
    }
}
