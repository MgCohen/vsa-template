namespace EngineCore.Tests;

using Operations.Domain.Shared;
using Umpire.Architecture;
using Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

public sealed class BadAppTests {
    const string Billing = "BadApp/Features/Billing";
    const string BillingPart = "Features/Billing";

    static readonly Lazy<IReadOnlyList<Finding>> AllFindings = new(() => FixtureApps.Bad.Findings());

    [Test]
    public void The_bad_app_has_only_the_known_findings() {
        Assert.That(AllFindings.Value, Has.Count.EqualTo(1), Lines(null));
    }

    [Test]
    public void A_finding_gives_the_full_path_of_its_file_and_its_line() {
        var finding = AllFindings.Value.Single(f => f.Code == "UMP020303");

        Assert.That(finding.File, Is.EqualTo(Path.Combine(FixtureApps.Root, "BadApp", "Features", "Billing", "Commands", "Invoices.cs")));
        Assert.That((finding.Severity, finding.Line), Is.EqualTo((FindingSeverity.Error, (int?)3)));
    }

    [Test]
    public void The_loader_gives_no_compiler_generated_type() {
        Assert.That(FixtureApps.Bad.Types.Select(t => t.Name.FullName), Has.None.Contains("<"));
    }

    [Test]
    public void A_type_without_the_traits_of_the_rule_gives_UMP020303() {
        Assert.That(Lines("UMP020303"), Is.EqualTo(
            $"{Billing}/Commands/Invoices.cs(3): error UMP020303: Invoices is in Commands ({BillingPart}/Commands), but it is not static, "
            + "so it breaks the rule \"Commands types are static\". Change the type, or move it to another part."));
    }

    [Test]
    public void The_type_facts_give_the_traits_and_the_member_attributes() {
        var billing = FixtureApps.Bad.FactsOf("BadApp.Billing.Commands.Billing");
        var paid = FixtureApps.Bad.FactsOf("BadApp.Billing.Domain.Paid");

        Assert.Multiple(() => {
            Assert.That(billing.Tags.Has<TypeTag.Static>(), Is.True);
            Assert.That(billing.Tags.Has<TypeTag.Sealed>(), Is.False);
            Assert.That(paid.Tags.Has(TypeTag.Kind.Delegate), Is.True);
            Assert.That(paid.Tags.Has<TypeTag.Sealed>() && paid.Tags.Has(TypeTag.Kind.Class), Is.False);
            Assert.That(billing.Tags.Has<TypeTag.Abstract>(), Is.False);
            Assert.That(billing.Relations.Where(r => r.Kind is RelationKind.Attribute or RelationKind.MemberAttribute).Select(r => r.Target.FullName), Has.Member("Kit.CommandAttribute"));
        });
    }

    static string Lines(string? code) =>
        string.Join(Environment.NewLine, AllFindings.Value.Where(f => code is null || f.Code == code).Select(FixtureApps.Line));
}
