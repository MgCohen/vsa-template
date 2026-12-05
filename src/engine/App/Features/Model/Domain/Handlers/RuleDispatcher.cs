namespace Umpire.CheckModel;

public static class RuleDispatcher {
    static readonly object Key = new();

    static readonly IReadOnlyList<Action<IReadOnlyList<LoadedRule>, CheckScope, Report>> Handlers = [
        Of(new AreHandler()),
        Of(new CountHandler()),
    ];

    public static void Run(Architecture app, IReadOnlyList<AppType> types, Report report) {
        var rules = app.Once(Key, () => app.Selector.Rules());
        var scope = new CheckScope(app, types);
        foreach (var handler in Handlers) {
            handler(rules, scope, report);
        }
    }

    static Action<IReadOnlyList<LoadedRule>, CheckScope, Report> Of<TVerb>(IRuleHandler<TVerb> handler) where TVerb : IVerb =>
        (rules, scope, report) => handler.Check([.. rules.Where(rule => rule.Verb is TVerb).Select(rule => rule.As<TVerb>())], scope, report);
}
