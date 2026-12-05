namespace Umpire.CheckModel;

sealed class MatchHandler : IRuleHandler<MatchVerb> {
    public RuleScope Scope => RuleScope.Type;

    public void Check(IReadOnlyList<LoadedRule<MatchVerb>> rules, CheckScope scope, Report report) {
        var app = scope.App;
        foreach (var type in scope.Types) {
            if (app.PlacementOf(type) is not { IsExternal: false, FollowsUser: false } subject || type.Content.IsAbstract || type.Content.IsStatic) {
                continue;
            }
            foreach (var rule in rules.Where(r => r.Subjects.Holds(subject.Part))) {
                if (rule.Verb.IsReverse) {
                    CheckTakers(app, rule, type, subject, report);
                } else {
                    Check(app, rule, type, subject, report);
                }
            }
        }
    }

    static void Check(Architecture app, LoadedRule<MatchVerb> rule, AppType type, Placement subject, Report report) {
        var isSure = app.Trust.IsSure(type) && app.Trust.AreSure(type.Content.BaseArguments);
        var takenName = app.Selector.Type(rule.Verb.Concept).Display;
        var taken = type.Content.BaseArguments.Select(app.TargetOf).OfType<Target>()
            .Where(t => !t.Placement.IsExternal && rule.Targets!.Holds(t.Placement.Part)).Distinct().ToList();
        if (taken.Count == 0) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} matches {subject.Part.Name} by its base type, but takes no {takenName}. "
                + $"Give its base type a {takenName} type argument, or move it.", type, isSure, rule.Text);
            return;
        }
        if (app.Selector.GroupOf(rule.Verb) is not { } concept) {
            return;
        }
        var group = concept.Display;
        var own = subject.Part.Groups.FirstOrDefault(g => app.Selector.Is(g, concept));
        foreach (var other in taken.Where(t => own is null || !IsSameInstance(own, subject, t.Placement))) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} in {subject.Where} takes {other.Name.Name} in {other.Placement.Where}: "
                + $"the rule \"{rule.Text}\" needs both in one {group}. "
                + $"Move {type.Name.Name} to the {group} of {other.Name.Name}, or take a type of its own {group}.", type, isSure, rule.Text);
        }
    }

    static void CheckTakers(Architecture app, LoadedRule<MatchVerb> rule, AppType type, Placement subject, Report report) {
        var takenName = app.Selector.Type(rule.Verb.Concept).Display;
        var takers = app.Types
            .Where(t => t.Content.BaseArguments.Any(a => a.FullName == type.Name.FullName))
            .Where(t => app.PlacementOf(t) is { IsExternal: false } placement && rule.Targets!.Holds(placement.Part))
            .Select(t => new PlacedType(t, app.PlacementOf(t)!))
            .ToList();
        if (takers.Count == 0) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} matches {subject.Part.Name} by its base type, but no {takenName} takes it. "
                + $"Use it as a type argument of the base type of a {takenName} type, or move it.", type,
                app.Trust.IsSure(type) && app.Trust.IsAllSure, rule.Text);
            return;
        }
        var isSure = app.Trust.IsSure(type) && app.Trust.AreSure(takers.Select(t => t.Type.Name));
        if (app.Selector.GroupOf(rule.Verb) is not { } concept) {
            return;
        }
        var group = concept.Display;
        var own = subject.Part.Groups.FirstOrDefault(g => app.Selector.Is(g, concept));
        foreach (var other in takers.Where(t => own is null || !IsSameInstance(own, subject, t.Placement))) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} in {subject.Where} is taken by {other.Type.Name.Name} in {other.Placement.Where}: "
                + $"the rule \"{rule.Text}\" needs both in one {group}. "
                + $"Move {type.Name.Name} to the {group} of {other.Type.Name.Name}, or take it in its own {group}.", type, isSure, rule.Text);
        }
    }

    static bool IsSameInstance(Part group, Placement subject, Placement other) =>
        group.Holds(other.Part) && group.Groups.All(g => subject.Value(g) == other.Value(g));
}
