namespace Umpire.CheckModel;

sealed class UseHandler : IRuleHandler<UseVerb> {
    public RuleScope Scope => RuleScope.Type;

    public void Check(IReadOnlyList<LoadedRule<UseVerb>> rules, CheckScope scope, Report report) {
        var app = scope.App;
        foreach (var type in scope.Types) {
            if (app.PlacementOf(type) is { } placement && Rules.IsChecked(placement)) {
                DeniedUses(app, type, placement, report);
                WideExposures(app, type, placement, report);
            }
        }
    }

    static void DeniedUses(Architecture app, AppType type, Placement from, Report report) {
        foreach (var use in ReferenceCheck.Uses(type)) {
            if (ReferenceCheck.Other(app, from, use.Key) is not { } to) {
                continue;
            }
            var decision = app.DecisionFor(from, to.Placement);
            if (decision.Permission != Permission.Deny) {
                continue;
            }
            var why = decision.Rule is null
                ? $"no rule allows it (DefaultPermission = {decision.Default})"
                : $"the rule \"{decision.Rule}\" denies it";
            var first = use.First();
            var position = Rules.PositionOf(app, type, first);
            Rules.Add(app, report, RuleCodes.DeniedUse,
                $"{type.Name.Name} in {from.Where} uses {to.Name.Name} in {to.Placement.Where}: {why}. "
                + "Remove the use, or change the rule in Rules.", first.File, position.Line, position.Column,
                app.Trust.IsSure(type) && app.Trust.IsSure(use.Key), decision.Rule is null ? null : Rules.RefsOf(app, type, decision.Rule));
        }
    }

    static void WideExposures(Architecture app, AppType type, Placement from, Report report) {
        foreach (var exposure in Exposure.Of(app, type)) {
            if (ReferenceCheck.Other(app, from, exposure.Target) is not { } to) {
                continue;
            }
            var decision = app.DecisionFor(from, to.Placement);
            if (decision is not { Permission: Permission.Allow, Rule: { } rule, Access: { } limit } || exposure.Access <= limit) {
                continue;
            }
            Rules.Add(app, report, RuleCodes.WideExposure,
                $"{type.Name.Name} in {from.Where} exposes {to.Name.Name} in {to.Placement.Where} "
                + $"in {exposure.Member} with {exposure.Access} access, but the rule \"{rule}\" allows {limit} at most. "
                + "Make the member less visible, or change the rule in Rules.", type,
                app.Trust.IsSure(type) && app.Trust.AreSure(ReferenceCheck.TargetsOf(type)), rule);
        }
    }
}
