using UmpireEngine;

namespace Rules.Tests;

public sealed class DisabledRuleTests {
    [Test]
    public void Each_disabled_rule_still_has_its_analyzer() {
        var ids = new EngineAnalyzer().SupportedDiagnostics.Select(d => d.Id);

        Assert.That(ids, Is.SupersetOf(Disabled()));
    }

    static IEnumerable<string> Disabled() =>
        Analyzer.AllRules.Where(rule => !rule.IsOnByDefault).Select(rule => rule.Id);
}
