namespace Umpire.CheckModel;

sealed class AreHandler : IRuleHandler<AreVerb> {
    public RuleScope Scope => RuleScope.Type;

    public void Check(IReadOnlyList<LoadedRule<AreVerb>> rules, CheckScope scope, Report report) {
        var app = scope.App;
        var traits = rules.Select(rule => (Rule: rule, Trait: ((TraitTag)rule.Verb.Trait).ToTrait())).ToList();
        foreach (var type in scope.Types) {
            if (app.PlacementOf(type) is not { FollowsUser: false } placement || !Rules.IsChecked(placement)) {
                continue;
            }
            foreach (var (rule, trait) in traits.Where(t => t.Rule.Subjects.Holds(placement.Part) && (!type.IsNested || t.Trait.ReadsNestedTypes))) {
                var fit = new TraitFit(type.Content);
                if (!fit.Has(trait)) {
                    Rules.Add(app, report, RuleCodes.WrongTrait,
                        $"{type.Name.Name} is in {placement.Where}, but {fit.Miss(trait)}, so it breaks the rule "
                        + $"\"{rule.Text}\". Change the type, or move it to another part.", type, app.Trust.IsSure(type), rule.Text);
                }
            }
        }
    }
}
