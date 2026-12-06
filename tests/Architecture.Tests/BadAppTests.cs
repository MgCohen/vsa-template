namespace EngineCore.Tests;

using Operations.Domain.Shared;
using Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

public sealed class BadAppTests {
    const string Billing = "BadApp/Features/Billing";
    const string BillingPart = "Features/Billing";

    static readonly Lazy<IReadOnlyList<Finding>> AllFindings = new(() => FixtureApps.Bad.Findings());

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void The_bad_app_has_only_the_known_findings() {
        Assert.That(AllFindings.Value, Has.Count.EqualTo(1), Lines(null));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_finding_gives_the_full_path_of_its_file_and_its_line() {
        var finding = AllFindings.Value.Single(f => f.Code == "UMP020303");

        Assert.That(finding.File, Is.EqualTo(Path.Combine(FixtureApps.Root, "BadApp", "Features", "Billing", "Commands", "Invoices.cs")));
        Assert.That((finding.Severity, finding.Line), Is.EqualTo((FindingSeverity.Error, (int?)3)));
    }

    [TestCase("InAsyncMethod")]
    [TestCase("InLambda")]
    [TestCase("InClosure")]
    [TestCase("InLocalFunction")]
    [TestCase("InIterator")]
    [Ignore("A use relation has no member: no rule reads the member of a use (F5). See docs/t3-findings.md.")]
    public void The_loader_gives_a_use_inside_compiler_generated_code_to_the_declaring_method(string method) {
        var handler = FixtureApps.Bad.Named("ArchiveInvoiceHandler");
        var uses = handler.References.Where(r => r.Fact.Member == method).Select(r => r.Fact.Target.Name);

        Assert.That(uses, Does.Contain("Invoice"));
    }

    [Test]
    public void The_loader_gives_no_compiler_generated_type() {
        Assert.That(FixtureApps.Bad.Types.Select(t => t.Name.FullName), Has.None.Contains("<"));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_type_without_the_traits_of_the_rule_gives_UMP020303() {
        Assert.That(Lines("UMP020303"), Is.EqualTo(
            $"{Billing}/Commands/Invoices.cs(3): error UMP020303: Invoices is in Commands ({BillingPart}/Commands), but it is not static, "
            + "so it breaks the rule \"Commands types are static\". Change the type, or move it to another part."));
    }

    [Test]
    public void The_type_facts_give_the_traits_and_the_member_attributes() {
        var billing = FixtureApps.Bad.Type("BadApp.Billing.Commands.Billing").Content;
        var paid = FixtureApps.Bad.Type("BadApp.Billing.Domain.Paid").Content;

        Assert.Multiple(() => {
            Assert.That(billing.IsStatic, Is.True);
            Assert.That(billing.IsSealed, Is.False);
            Assert.That(paid.Kind, Is.EqualTo(TypeKind.Delegate));
            Assert.That(paid.IsSealed && paid.Kind == TypeKind.Class, Is.False);
            Assert.That(billing.IsAbstract, Is.False);
            Assert.That(billing.Attributes.Select(a => a.Type.FullName), Has.Member("Kit.CommandAttribute"));
        });
    }

    static string Lines(string? code) =>
        string.Join(Environment.NewLine, AllFindings.Value.Where(f => code is null || f.Code == code).Select(FixtureApps.Line));
}
