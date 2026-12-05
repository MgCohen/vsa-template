namespace Umpire.CheckModel;

public static class RuleDispatcher {
    static readonly object Key = new();

    public static void Run(Architecture app, IReadOnlyList<AppType> types, Report report) {
        var rules = app.Once(Key, () => app.Selector.Rules());
        var scope = new CheckScope(app, types);
        new AreHandler().Check([.. rules.Where(rule => rule.Verb is AreVerb).Select(rule => rule.As<AreVerb>())], scope, report);
    }
}
