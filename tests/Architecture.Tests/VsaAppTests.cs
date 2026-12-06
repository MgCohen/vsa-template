namespace EngineCore.Tests;

using Umpire.Vsa.Definition;
using Umpire.Messages.Contracts;

public sealed class VsaAppTests {
    const string Notebook = "VsaApp/App/Features/Notebook/";
    const string Shop = "VsaApp/App/Features/Shop/";

    static readonly Lazy<CheckedApp> VsaMap =
        new(() => FixtureApps.Load(new VsaDefinition(), AppContext.BaseDirectory, FixtureApps.Block("VsaApp")));

    static readonly string[] Known = [
        Shop + "Domain/Shared/Price.cs(3): error UMP020303",
        Shop + "Domain/Shared/Price.cs(15): error UMP020303",
        Shop + "Domain/Shared/Slot.cs(3): error UMP020303",
        Shop + "Slices/Sell/SellRequest.cs(6): error UMP020303",
        Shop + "Slices/Sell/SellResponse.cs(5): error UMP020303",
    ];

    static IReadOnlyList<string> Findings => [.. VsaMap.Value.Findings().Select(FixtureApps.Line)];

    [Test]
    public void A_host_that_names_a_module_root_in_a_fixed_list_gives_no_finding() =>
        Assert.That(Findings, Has.None.Contains("App/Host/FixedHost.cs"));

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [TestCase(Shop + "Slices/Sell/SellRequest.cs", "UMP020303", "it is not record or abstract")]
    [TestCase(Shop + "Slices/Sell/SellResponse.cs", "UMP020303", "it is not record or abstract")]
    [TestCase(Shop + "Domain/Shared/Price.cs", "UMP020303", "Price is in Domain.Shared (App/Features/Shop/Domain/Shared), but it is not immutable (Count, Changed, Amount can change)")]
    [TestCase(Shop + "Domain/Shared/Price.cs", "UMP020303", "Tag is in Domain.Shared (App/Features/Shop/Domain/Shared), but it is not immutable (Text can change)")]
    [TestCase(Shop + "Domain/Shared/Slot.cs", "UMP020303", "it is not immutable (Index can change)")]
    public void The_VSA_app_gives_the_finding_of_each_case(string file, string code, string text) {
        Assert.That(Findings, Has.Some.StartsWith(file).And.Contains($"error {code}: ").And.Contains(text));
    }

    [TestCase(Notebook + "Slices/Shared/NoteTitle.cs")]
    [TestCase(Notebook + "Slices/GetNote/")]
    [TestCase(Notebook + "Slices/ReadNote/")]
    [TestCase("VsaApp/App/Plugins/Tools/Infrastructure/ToolClock.cs")]
    [TestCase("VsaApp/App/Plugins/Clock/")]
    [TestCase("VsaApp/App/Plugins/Clock/Infrastructure/ClockHubStep.cs")]
    [TestCase(Shop + "Domain/Shared/Amount.cs")]
    [TestCase(Shop + "Domain/Shared/Discount.cs")]
    [TestCase(Shop + "Presenters/ShopPresenter.cs")]
    [TestCase(Shop + "Slices/LogSale/LogSaleHandler.cs")]
    [TestCase(Shop + "Slices/Refund/")]
    [TestCase(Shop + "Slices/Sell/SellHandler.cs")]
    public void A_file_that_follows_the_rules_gives_no_finding(string file) {
        Assert.That(Findings, Has.None.StartsWith(file));
    }

    [TestCase("GetNoteValidator", "Slice.Validators")]
    [TestCase("TitleCheck", "Handlers.Requests")]
    [TestCase("ShortTitleCheck", "Handlers.Requests")]
    public void A_type_in_a_slice_binds_to_its_part(string type, string part) {
        var placement = VsaMap.Value.Architecture.PlacementOf(VsaMap.Value.Named(type))!;

        Assert.That(placement.Part.Name, Is.EqualTo(part));
    }

    [Test]
    public void A_settings_module_with_a_nested_type_and_a_lambda_gives_no_count_finding() {
        Assert.Multiple(() => {
            Assert.That(VsaMap.Value.PlaceOf("VsaApp.Features.Settled.SettledModule")?.Part.Name, Is.EqualTo("Feature"));
            Assert.That(VsaMap.Value.PlaceOf("VsaApp.Features.Settled.SettledSettings")?.Part.Name, Is.EqualTo("Module.Settings"));
            Assert.That(Findings, Has.None.Contains("Features/Settled/"));
        });
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void The_VSA_app_gives_only_the_known_findings() {
        var actual = Findings.Select(line => line[..(line.IndexOf("error ", StringComparison.Ordinal) + "error UMP000000".Length)]);

        Assert.That(actual, Is.EquivalentTo(Known), string.Join(Environment.NewLine, actual));
    }
}
