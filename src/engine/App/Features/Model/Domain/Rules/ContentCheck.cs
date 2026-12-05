namespace Umpire.CheckModel;

public static class ContentCheck {
    public static void Run(Architecture app, IReadOnlyList<AppType> types, Report report) {
        foreach (var type in types) {
            if (app.PlacementOf(type) is not { FollowsUser: false } placement || !Rules.IsChecked(placement)) {
                continue;
            }
            if (!type.IsNested) {
                Name(app, type, placement, report);
            }
        }
    }

    static void Name(Architecture app, AppType type, Placement placement, Report report) {
        if (placement.Part.NameRule is not { } rule) {
            return;
        }
        var name = new NameFit(rule, app.Parts, placement, type.Name.Name);
        if (!name.Fits) {
            Rules.Add(app, report, RuleCodes.WrongName,
                $"{type.Name.Name} is in {placement.Where}, but the name of a {placement.Part.Name} type {name.Text}. "
                + $"Rename it to {name.Fix}, or move it.", type, app.Trust.IsSure(type));
        }
    }
}
