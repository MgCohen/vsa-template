namespace Umpire.CheckModel;

public sealed class ContentCheck : ArchCheck {
    static readonly Code wrongName = new(RuleCodes.WrongName, "The name of a type does not fit the name rule of its part");

    public override IReadOnlyList<Code> Codes => [wrongName];

    protected override void Check(AppType type, Architecture app, Report report) {
        if (app.PlacementOf(type) is { FollowsUser: false } placement && Rules.IsChecked(placement) && !type.IsNested) {
            Name(app, type, placement, report);
        }
    }

    static void Name(Architecture app, AppType type, Placement placement, Report report) {
        if (placement.Part.NameRule is not { } rule) {
            return;
        }
        var name = new NameFit(rule, app.Parts, placement, type.Name.Name);
        if (!name.Fits) {
            Rules.Add(app, report, wrongName.Id,
                $"{type.Name.Name} is in {placement.Where}, but the name of a {placement.Part.Name} type {name.Text}. "
                + $"Rename it to {name.Fix}, or move it.", type, app.Trust.IsSure(type));
        }
    }
}
