namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

sealed class CountHandler : IRuleHandler<ICountVerb> {
    static readonly object Key = new();

    public RuleScope Scope => RuleScope.Run;

    public void Check(IReadOnlyList<LoadedRule<ICountVerb>> rules, CheckScope scope, Report report) {
        var app = scope.App;
        var failures = app.Once(Key, () => Failures(app, rules));
        foreach (var type in scope.Types) {
            foreach (var failure in failures[type]) {
                Rules.Add(app, report, RuleCodes.Count, failure.Text, type, app.Trust.IsAllSure, failure.Rule);
            }
        }
    }

    static ILookup<AppType, CountFailure> Failures(Architecture app, IReadOnlyList<LoadedRule<ICountVerb>> rules) {
        var placed = app.Types.Select(t => app.PlacementOf(t) is { } p ? new PlacedType(t, p) : null).OfType<PlacedType>().ToList();
        var selector = app.Selector;
        return rules.Select(rule => new CountRun(app, RuleOf(selector, app.Parts, rule), placed, rule.Text))
            .Concat(Required(selector, app.Parts).Select(rule => new CountRun(app, rule, placed, null)))
            .SelectMany(run => run.Failures())
            .ToLookup(f => f.At);
    }

    static CountRule RuleOf(Selector selector, IReadOnlyList<Part> parts, LoadedRule<ICountVerb> rule) {
        var subjects = rule.Subjects.Parts.Select(p => p.Position).ToList();
        var limits = rule.Verb.Limits;
        var min = limits.FirstOrDefault(l => l.Type is Limit.AtLeast or Limit.Exactly)?.Value;
        var max = limits.FirstOrDefault(l => l.Type is Limit.AtMost or Limit.Exactly)?.Value;
        var oneKind = rule.Verb.Modifiers.Any(m => m.Type == Modifier.OneKind);
        if (rule.Verb is CountVerb count) {
            var counted = selector.Type(count.Concept);
            var depth = ModifierOptions.Read(count.Modifiers).Depth;
            var countedParts = parts.Where(p => depth == Api.Depth.Self ? selector.Is(p, counted) : InFamily(p, counted));
            return new CountRule([], subjects, false, false, false,
                new CountedTypes(false, [.. countedParts.Select(p => p.Position)], counted,
                    depth is { } own ? own == Api.Depth.Self ? Depth.Self : Depth.WithChildren : null),
                oneKind, min, max);
        }
        var types = (CountTypesVerb)rule.Verb;
        var self = selector.Data.Rules[rule.Index].Selection.Entries.All(e => ModifierOptions.Read(e.Modifiers).Depth == Api.Depth.Self);
        var of = selector.Type(types.Of);
        return new CountRule([], subjects, false, true, false,
            new CountedTypes(!self, self ? subjects : [], null, null, of.FullName == "System.Object" ? null : of), oneKind, min, max);
    }

    static IEnumerable<CountRule> Required(Selector selector, IReadOnlyList<Part> parts) {
        foreach (var part in parts) {
            var row = selector.RowOf(part);
            if (row.Type == DataPart.External) {
                continue;
            }
            var atCallSite = row.Modifiers.OfType<TypeRequired>().ToList();
            foreach (var type in row.Types) {
                var required = atCallSite.LastOrDefault(r => r.Of == type) is { } own ? own.IsRequired : part.Options.Required;
                if (!required) {
                    continue;
                }
                var group = part.Groups.Count > 0 ? part.Groups[0] : null;
                yield return new CountRule(
                    [], group is null ? [] : [group.Position], group is null, false, true,
                    new CountedTypes(false, [part.Position], null, null, selector.Type(type)), false, 1);
            }
        }
    }

    static bool InFamily(Part part, TypeName concept) =>
        part.Concept.FullName == concept.FullName || part.Concept.FullName.StartsWith(concept.FullName + "+", StringComparison.Ordinal);
}
