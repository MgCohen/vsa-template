namespace Umpire.CheckModel;

static class MatchCheck {
    public static void Run(Architecture app, AppType type, Placement subject, Report report) {
        if (subject.FollowsUser || type.Content.IsAbstract || type.Content.IsStatic) {
            return;
        }
        foreach (var rule in app.Definition.Matches.Where(m => m.Parts.Contains(subject.Part.Position))) {
            if (rule.IsReverse) {
                CheckTakers(app, rule, type, subject, report);
            } else {
                Check(app, rule, type, subject, report);
            }
        }
    }

    static void Check(Architecture app, MatchRule rule, AppType type, Placement subject, Report report) {
        var isSure = app.Trust.IsSure(type) && app.Trust.AreSure(type.Content.BaseArguments);
        var taken = type.Content.BaseArguments.Select(app.TargetOf).OfType<Target>()
            .Where(t => !t.Placement.IsExternal && rule.TakenParts.Contains(t.Placement.Part.Position)).Distinct().ToList();
        if (taken.Count == 0) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} matches {subject.Part.Name} by its base type, but takes no {rule.Taken.Display}. "
                + $"Give its base type a {rule.Taken.Display} type argument, or move it.", type, isSure);
            return;
        }
        if (rule.Group is not { } concept) {
            return;
        }
        var group = concept.Display;
        var own = subject.Part.Groups.FirstOrDefault(g => rule.GroupParts.Contains(g.Position));
        foreach (var other in taken.Where(t => own is null || !IsSameInstance(own, subject, t.Placement))) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} in {subject.Where} takes {other.Name.Name} in {other.Placement.Where}: "
                + $"the rule \"{rule}\" needs both in one {group}. "
                + $"Move {type.Name.Name} to the {group} of {other.Name.Name}, or take a type of its own {group}.", type, isSure);
        }
    }

    static void CheckTakers(Architecture app, MatchRule rule, AppType type, Placement subject, Report report) {
        var takers = app.Types
            .Where(t => t.Content.BaseArguments.Any(a => a.FullName == type.Name.FullName))
            .Where(t => app.PlacementOf(t) is { IsExternal: false } placement && rule.TakenParts.Contains(placement.Part.Position))
            .Select(t => new PlacedType(t, app.PlacementOf(t)!))
            .ToList();
        if (takers.Count == 0) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} matches {subject.Part.Name} by its base type, but no {rule.Taken.Display} takes it. "
                + $"Use it as a type argument of the base type of a {rule.Taken.Display} type, or move it.", type,
                app.Trust.IsSure(type) && app.Trust.IsAllSure);
            return;
        }
        var isSure = app.Trust.IsSure(type) && app.Trust.AreSure(takers.Select(t => t.Type.Name));
        if (rule.Group is not { } concept) {
            return;
        }
        var group = concept.Display;
        var own = subject.Part.Groups.FirstOrDefault(g => rule.GroupParts.Contains(g.Position));
        foreach (var other in takers.Where(t => own is null || !IsSameInstance(own, subject, t.Placement))) {
            Rules.Add(app, report, RuleCodes.Match,
                $"{type.Name.Name} in {subject.Where} is taken by {other.Type.Name.Name} in {other.Placement.Where}: "
                + $"the rule \"{rule}\" needs both in one {group}. "
                + $"Move {type.Name.Name} to the {group} of {other.Type.Name.Name}, or take it in its own {group}.", type, isSure);
        }
    }

    static bool IsSameInstance(Part group, Placement subject, Placement other) =>
        group.Holds(other.Part) && group.Groups.All(g => subject.Value(g) == other.Value(g));
}
