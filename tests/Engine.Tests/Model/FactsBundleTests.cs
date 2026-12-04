using Umpire.CheckModel;
using Umpire.CheckModel.Export;

namespace Engine.Tests.Model;

public sealed class FactsBundleTests {
    static readonly FactsDocument kernel = new(ProjectFacts.CurrentFormat, Types: [
        Local("Core.Bus", "Core.Kernel", "/_/Kernel/Bus.cs", Relation(FactsRelation.Implements, 1)),
        Outside("Core.IBus", "Core.Contracts"),
    ]);
    static readonly FactsDocument contracts = new(ProjectFacts.CurrentFormat, Types: [
        Local("Core.IBus", "Core.Contracts", "/_/Contracts/IBus.cs"),
    ]);
    static readonly FactsDocument pack = new(ProjectFacts.CurrentFormat, Types: [
        Outside("Core.IBus", "Core.Contracts"),
        Local("Pack.Handler", "Pack.Handlers", "/_/Pack/Handler.cs",
            Relation(FactsRelation.Use, 0), Relation(FactsRelation.Base, 2)),
        Outside("System.Object", "netstandard"),
    ]);

    [Test]
    public void The_types_of_the_runtime_projects_of_a_bundle_are_local_types_of_the_bundle() {
        var core = Bundles().Single(b => b.Assembly == "Core").Document.Types!;

        Assert.That(core.Select(t => $"{t.Name}, {t.Assembly}, {t.Local}"), Is.EqualTo(new[] {
            "Core.Bus, Core, True", "Core.IBus, Core, True" }));
        Assert.That(core[0].Relations.Single().Target, Is.EqualTo(1));
    }

    [Test]
    public void A_type_of_another_bundle_takes_the_name_of_that_bundle() {
        var types = Bundles().Single(b => b.Assembly == "Pack").Document.Types!;

        Assert.That(types.Select(t => $"{t.Name}, {t.Assembly}, {t.Local}"), Is.EqualTo(new[] {
            "Core.IBus, Core, False", "Pack.Handler, Pack, True", "System.Object, netstandard, False" }));
        Assert.That(types[1].Relations.Select(r => $"{r.Type} {r.Target}"), Is.EqualTo(new[] { "base 2", "use 0" }));
    }

    [Test]
    public void An_outside_type_keeps_its_base_chain() {
        var tests = new FactsDocument(ProjectFacts.CurrentFormat, Types: [
            Outside("NUnit.Attribute", "nunit", Relation(FactsRelation.Base, 2)),
            Local("Pack.Test", "Pack.Tests", "/_/Pack/Test.cs", Relation(FactsRelation.Attribute, 3)),
            Outside("System.Attribute", "netstandard"),
            Outside("NUnit.SetUp", "nunit", Relation(FactsRelation.Base, 0)),
        ]);

        var types = FactsBundle.Of([new BundleSources("Pack", [tests])]).Single().Document.Types!;

        Assert.That(types.Select(t => $"{t.Name} {string.Join(",", t.Relations.Select(r => types[r.Target].Name))}"),
            Is.EqualTo(new[] {
                "NUnit.Attribute System.Attribute", "NUnit.SetUp NUnit.Attribute",
                "Pack.Test NUnit.SetUp", "System.Attribute ",
            }));
    }

    static IReadOnlyList<BundleFacts> Bundles() =>
        FactsBundle.Of([new BundleSources("Core", [kernel, contracts]), new BundleSources("Pack", [pack])]);

    static FactsEntry Local(string name, string assembly, string path, params FactsRelation[] relations) =>
        new(true, name, assembly, [path], [], relations);

    static FactsEntry Outside(string name, string assembly, params FactsRelation[] relations) =>
        new(false, name, assembly, [], [], relations);

    static FactsRelation Relation(string type, int target) => new(type, target, []);
}
