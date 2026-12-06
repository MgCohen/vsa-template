namespace EngineCore.Tests;

using System.Reflection;
using Operations.Domain.Shared;
using StateHelpers;
using Umpire.CheckModel;
using Umpire.Config;
using Finding = Operations.Domain.Shared.Finding;

public sealed class ArchitectureRuleTests {
    [Test]
    public void The_rules_give_the_codes_of_the_architecture_findings() =>
        Assert.That(Codes(), Is.EqualTo(new[] {
            "UMP020205", "UMP020206",
            "UMP020303",
        }));

    [Test]
    public void Other_code_finds_a_rule_by_its_name() {
        Assert.Multiple(() => {
            Assert.That(RuleCodes.WrongTrait, Is.EqualTo("UMP020303"));
        });
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_severity_of_none_in_the_config_turns_a_rule_off() {
        var findings = Bad("umpire.UMP020303.severity = \"none\"");

        Assert.That(findings.Where(f => f.Code == RuleCodes.WrongTrait), Is.Empty);
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_severity_in_the_config_replaces_the_severity_of_the_rule() {
        var findings = Bad("umpire.UMP020303.severity = \"warning\"").Where(f => f.Code == RuleCodes.WrongTrait);

        Assert.That(findings.Select(f => f.Severity).Distinct(), Is.EqualTo(new[] { FindingSeverity.Warning }));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_severity_of_a_rule_matches_its_key_with_no_case() =>
        Assert.That(Bad("UMPIRE.ump020303.SEVERITY = \"none\"").Where(f => f.Code == RuleCodes.WrongTrait), Is.Empty);

    [Test]
    public void The_engine_reads_the_nearest_config_file_above_the_block_folder() {
        var root = Directory.CreateTempSubdirectory("umpire-config").FullName;
        try {
            var block = Directory.CreateDirectory(Path.Combine(root, "App", "Block")).FullName;
            File.WriteAllText(Path.Combine(root, "App", UmpireConfig.FileName), "umpire.UMP020303.severity = \"none\"");
            using var state = new StateBlock(block);

            var settings = StateModel.Config(new StateInput(block), block, state.Files);

            Assert.That(settings.SeverityOf(RuleCodes.WrongTrait, Severity.Error), Is.Null);
        } finally {
            Directory.Delete(root, recursive: true);
        }
    }

    static IReadOnlyList<string> Codes() => [.. typeof(RuleCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral).Select(f => (string)f.GetValue(null)!).Order(StringComparer.Ordinal)];

    static IReadOnlyList<Finding> Bad(params string[] lines) =>
        FixtureApps.Load(new BadDefinition(), AppContext.BaseDirectory, FixtureApps.Block("BadApp"),
            config: UmpireConfig.Parse(string.Join("\n", lines)).Values()).Findings();
}
