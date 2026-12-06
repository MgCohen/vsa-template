namespace EngineCore.Tests;

using Umpire.Vsa.Definition;

public sealed class SlimModelTests {
    static readonly Lazy<CheckedApp> vsa =
        new(() => FixtureApps.Load(new VsaDefinition(), AppContext.BaseDirectory, FixtureApps.Block("VsaApp")));

    static readonly Lazy<CheckedApp> layered =
        new(() => FixtureApps.Load(new LayeredDefinition(), AppContext.BaseDirectory, FixtureApps.Block("LayeredApp")));

    static readonly string[] apps = ["GoodApp", "BadApp", "VsaApp", "LayeredApp"];

    [TestCaseSource(nameof(apps))]
    public void The_slim_model_binds_each_type_as_the_old_model(string name) {
        var app = App(name);
        var old = app.Types
            .Where(t => t.Placement is { IsExternal: false })
            .Select(t => $"{t.Name.FullName} -> {t.Placement!.Part.Name} ({t.Placement.Path})")
            .Order(StringComparer.Ordinal);
        var slim = app.Arch.Map.Instances
            .Select(i => $"{i.Type.FullName} -> {i.Part.Name} ({i.Path})")
            .Order(StringComparer.Ordinal);

        Assert.Multiple(() => {
            Assert.That(slim, Is.Not.Empty);
            Assert.That(slim, Is.EqualTo(old));
        });
    }

    [TestCaseSource(nameof(apps))]
    public void The_slim_model_has_the_unmapped_types_of_the_old_model(string name) {
        var app = App(name);

        Assert.That(
            app.Arch.Map.Unmapped.Select(t => t.FullName).Order(StringComparer.Ordinal),
            Is.EqualTo(app.Unmapped.Select(t => t.Name.FullName).Order(StringComparer.Ordinal)));
    }

    static CheckedApp App(string name) => name switch {
        "GoodApp" => FixtureApps.Good,
        "BadApp" => FixtureApps.Bad,
        "VsaApp" => vsa.Value,
        _ => layered.Value,
    };
}
