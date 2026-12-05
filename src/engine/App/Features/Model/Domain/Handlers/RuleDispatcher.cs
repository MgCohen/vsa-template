namespace Umpire.CheckModel;

public static class RuleDispatcher {
    static readonly IReadOnlyList<Action<IReadOnlyList<LoadedRule>, CheckScope, Report>> Handlers = [
        Of(new UseHandler()),
        Of(new AreHandler()),
        Of(new CountHandler()),
        Of(new MatchHandler()),
    ];

    public static void Run(Architecture app, IReadOnlyList<AppType> types, Report report) {
        var scope = new CheckScope(app, types);
        foreach (var handler in Handlers) {
            handler([.. app.Rules, .. app.Matches], scope, report);
        }
    }

    static Action<IReadOnlyList<LoadedRule>, CheckScope, Report> Of<TVerb>(IRuleHandler<TVerb> handler) where TVerb : IVerb =>
        (rules, scope, report) => handler.Check([.. rules.Where(rule => rule.Verb is TVerb).Select(rule => rule.As<TVerb>())], scope, report);
}
