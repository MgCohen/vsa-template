namespace Umpire.CheckModel;

static class Rules {
    public static void Add(Architecture app, Report report, string code, string text, AppType at, bool isSure, string? rule = null) {
        var position = PositionOf(app, at);
        Add(app, report, code, text, at.File, position.Line, position.Column, isSure, rule is null ? null : RefsOf(app, at, rule));
    }

    public static SourcePosition PositionOf(Architecture app, AppType type) => type.Line > 0
        ? new SourcePosition(type.Line, type.Column)
        : app.Files.Find(type.File, WordOf(type.Name), 0, true) ?? SourcePosition.None;

    public static SourcePosition PositionOf(Architecture app, AppType type, AppReference use) => use.Fact.Line > 0
        ? new SourcePosition(use.Fact.Line, use.Fact.Column)
        : app.Files.Find(use.File, WordOf(use.Fact.Target), PositionOf(app, type).Line, false) ?? SourcePosition.None;

    static string WordOf(TypeName name) => name.Name.Split('`')[0];

    public static void Add(
        Architecture app, Report report, string code, string text, string? file, int line, int column, bool isSure,
        (RuleRef Rule, TypeRef Subject)? refs = null) {
        if (app.Inputs.Config.SeverityOf(code, Severity.Error) is not { } severity) {
            return;
        }
        var isCertain = isSure && app.Trust.IsBlockCurrent;
        if (!isCertain) {
            report.Doubt();
        }
        report.Add(new Finding(code, severity == Severity.Error && !isCertain ? Severity.Warning : severity, text, file, line, column) {
            Rule = refs?.Rule,
            Subject = refs?.Subject,
        });
    }

    internal static (RuleRef Rule, TypeRef Subject) RefsOf(Architecture app, AppType at, string rule) {
        var part = app.PlacementOf(at) is { } placement ? app.Selector.RowOf(placement.Part).Id : null;
        return (new RuleRef(rule, part), new TypeRef(at.Name.FullName, part));
    }

    public static bool IsChecked(Placement placement) => !placement.IsExternal && !placement.Part.IsBlockPlace;
}
