namespace Rules.Tests;

using CodeCheck.Slices.CheckCode;
using Operations.Domain.Shared;

public sealed class RuleOffNoticeTests {
    [Test]
    public void A_rule_that_the_config_turns_off_gives_one_info_notice() {
        var run = NoDefaultRule.Run("umpire.UMP010199.severity = \"none\"");

        var notice = run.Notices.Single();
        Assert.That(notice.Code, Is.EqualTo(CodeRule.OffNotice.Id));
        Assert.That(notice.Severity, Is.EqualTo(FindingSeverity.Info));
        Assert.That(notice.Message, Does.Contain("UMP010199"));
    }
}
