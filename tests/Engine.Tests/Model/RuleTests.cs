namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class RuleTests {
    [Test]
    public void The_model_module_runs_the_checks_in_a_fixed_order() =>
        Assert.That(Model.ModelModule.Checks, Is.EqualTo(new[] {
            typeof(DataCheck),
        }));

    [Test]
    public void Each_rule_code_has_one_check_and_its_own_title() {
        var codes = StateHelpers.ModelChecks.All.SelectMany(check => check.Codes).ToList();

        Assert.Multiple(() => {
            Assert.That(codes.Select(c => c.Id).Except([DataCodes.NoFacts, DataCodes.OldFacts]), Is.EquivalentTo(RuleCodes.All));
            Assert.That(codes.Select(c => c.Id), Is.Unique);
            Assert.That(codes.Select(c => c.Title), Is.Unique);
        });
    }

    [Test]
    public void A_report_with_findings_succeeded_and_a_failed_report_has_a_reason() {
        var found = new Report();
        found.Add(new Finding("UMP020101", Severity.Error, "text"));
        var failed = new Report();
        failed.Fail("the definition is missing");

        Assert.Multiple(() => {
            Assert.That(found.Succeeded, Is.True);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(failed.Reason, Is.EqualTo("the definition is missing"));
        });
    }
}
