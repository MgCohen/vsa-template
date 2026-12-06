namespace Umpire.CheckModel;

static class Rules {
    public static void Add(Architecture app, Report report, string code, string text, AppType at, bool isSure) {
        var position = PositionOf(app, at);
        Add(app, report, code, text, at.File, position.Line, position.Column, isSure, at.Name);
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
        TypeName? type = null) =>
        report.Add(code, text, file, line, column, isSure, type);

    public static bool IsChecked(Placement placement) => !placement.IsExternal && !placement.Part.IsBlockPlace;
}
