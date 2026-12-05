namespace Umpire.CheckModel;

public interface IRuleHandler<TVerb> where TVerb : IVerb {
    RuleScope Scope { get; }

    void Check(IReadOnlyList<LoadedRule<TVerb>> rules, CheckScope scope, Report report);
}
