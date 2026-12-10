using Jobs.Slices.BuildJob;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Umpire.CheckModel;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class FindingTests {
    const string RuleCode = "UMP020303";

    [Test]
    public void The_mode_Warn_lowers_an_error_of_a_rule_and_keeps_the_first_severity() {
        var finding = new Finding(RuleCode, FindingSeverity.Error, "text");

        var reported = new BuildJobReport(ReportMode.Warn, [finding]).Reported.Single();

        Assert.That(reported.Severity, Is.EqualTo(FindingSeverity.Warning));
        Assert.That(reported.Lowered, Is.EqualTo(new Lowered(FindingSeverity.Error, LoweredReason.Mode)));
    }

    [Test]
    public void The_mode_Warn_keeps_an_error_of_the_compiler() {
        var finding = new Finding("CS0103", FindingSeverity.Error, "text");

        var reported = JobReport.Of(ReportMode.Warn, [finding]).Single();

        Assert.That(reported, Is.EqualTo(finding));
    }

    [Test]
    public void The_report_gives_each_finding_one_time_in_the_order_of_file_line_column_and_code() {
        var late = new Finding(RuleCode, FindingSeverity.Error, "b", "B.cs", 2, 1);
        var early = new Finding(RuleCode, FindingSeverity.Error, "a", "A.cs", 9, 1);
        var noFile = new Finding("UMP030805", FindingSeverity.Warning, "c");

        var reported = JobReport.Of(ReportMode.Error, [late, early, late, noFile]);

        Assert.That(reported, Is.EqualTo(new[] { noFile, early, late }));
    }

    [Test]
    public void A_finding_with_old_facts_is_a_warning_with_the_reason() {
        var report = new Report();

        report.Add(new Finding(RuleCode, FindingSeverity.Error, "text"), isSure: false);

        var finding = report.Findings.Single();
        Assert.Multiple(() => {
            Assert.That(finding.Kind, Is.EqualTo(FindingKind.Rule));
            Assert.That(finding.Severity, Is.EqualTo(FindingSeverity.Warning));
            Assert.That(finding.Lowered, Is.EqualTo(new Lowered(FindingSeverity.Error, LoweredReason.OldFacts)));
            Assert.That(report.IsComplete, Is.False);
        });
    }

    [Test]
    public void The_severity_setting_none_turns_a_code_off() {
        var config = CheckConfig.Of(ReportMode.Error) with { Severities = new Dictionary<string, string> { [RuleCode] = "none" } };

        Assert.That(config.Apply(new Finding(RuleCode, FindingSeverity.Error, "text")), Is.Null);
    }

    [Test]
    public void Two_findings_with_the_same_fix_data_are_equal() {
        var one = new Finding(RuleCode, FindingSeverity.Error, "text") { Data = new Dictionary<string, string> { ["trait"] = "static" } };
        var other = one with { Data = new Dictionary<string, string> { ["trait"] = "static" } };

        Assert.That(JobReport.Of(ReportMode.Error, [one, other]), Has.Count.EqualTo(1));
    }
}
