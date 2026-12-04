namespace Umpire.CheckModel;

sealed class DataCounts {
    readonly IReadOnlyList<DataNode> nodes;
    readonly DataResolve resolve;

    public DataCounts(IReadOnlyList<DataNode> nodes, DataResolve resolve) {
        this.nodes = nodes;
        this.resolve = resolve;
    }

    public CountRule? Of(DataRule rule) => rule.Verb switch {
        CountVerb count => Count(rule, count),
        CountTypesVerb types => Types(rule, types),
        _ => null,
    };

    public IEnumerable<CountRule> Required() {
        foreach (var node in nodes.Where(n => !n.IsExternal)) {
            var atCallSite = node.Row.Modifiers.OfType<TypeRequired>().ToList();
            foreach (var type in node.Row.Types) {
                var required = atCallSite.LastOrDefault(r => r.Of == type) is { } own ? own.IsRequired : node.Options.Required == true;
                if (!required) {
                    continue;
                }
                var group = node.Groups.Count > 0 ? node.Groups[0] : null;
                yield return new CountRule(
                    [], group is null ? [] : [group.Position], group is null, false, true,
                    new CountedTypes(false, [node.Position], null, null, resolve.Type(type)), false, 1);
            }
        }
    }

    static int? Min(IReadOnlyList<ILimit> limits) =>
        limits.FirstOrDefault(l => l.Type is Limit.AtLeast or Limit.Exactly)?.Value;

    static int? Max(IReadOnlyList<ILimit> limits) =>
        limits.FirstOrDefault(l => l.Type is Limit.AtMost or Limit.Exactly)?.Value;

    static bool OneKind(IReadOnlyList<IModifier> modifiers) => modifiers.Any(m => m.Type == Modifier.OneKind);

    CountRule Count(DataRule rule, CountVerb verb) {
        var entries = resolve.Entries(rule.Selection);
        var counted = resolve.Type(verb.Concept);
        var depth = ModifierOptions.Read(verb.Modifiers).Depth;
        var parts = nodes.Where(n => depth == Umpire.Architecture.Depth.Self ? n.Is(counted) : n.InFamily(counted));
        return new CountRule(
            entries, [.. resolve.Subjects(entries).Select(n => n.Position)], false, false, false,
            new CountedTypes(false, [.. parts.Select(n => n.Position)], counted,
                depth is { } own ? own == Umpire.Architecture.Depth.Self ? Depth.Self : Depth.WithChildren : null),
            OneKind(verb.Modifiers), Min(verb.Limits), Max(verb.Limits));
    }

    CountRule Types(DataRule rule, CountTypesVerb verb) {
        var entries = resolve.Entries(rule.Selection);
        var subjects = resolve.Subjects(entries).Select(n => n.Position).ToList();
        var self = entries.All(entry => entry.Depth == Depth.Self);
        return new CountRule(
            entries, subjects, false, true, false,
            new CountedTypes(!self, self ? subjects : [], null, null, resolve.CountedType(verb.Of)),
            OneKind(verb.Modifiers), Min(verb.Limits), Max(verb.Limits));
    }
}
