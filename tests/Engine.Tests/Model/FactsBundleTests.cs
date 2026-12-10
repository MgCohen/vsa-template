using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Relation = Umpire.Architecture.Relation;

namespace Engine.Tests.Model;

[Parallelizable(ParallelScope.Self)]
public sealed class FactsBundleTests {
    static readonly TypeRef bus = new("Core.Bus", "Core.Kernel");
    static readonly TypeRef iBus = new("Core.IBus", "Core.Contracts");
    static readonly TypeRef handler = new("Pack.Handler", "Pack.Handlers");
    static readonly TypeRef objectType = new("System.Object", "netstandard");

    static readonly FactsDocument kernel = new(new FactsId("Core.Kernel"), ProjectFacts.CurrentFormat, types: [
        Local(bus, "/_/Kernel/Bus.cs", Link(RelationKind.Implements, iBus)),
        Outside(iBus),
    ]);
    static readonly FactsDocument contracts = new(new FactsId("Core.Contracts"), ProjectFacts.CurrentFormat, types: [
        Local(iBus, "/_/Contracts/IBus.cs"),
    ]);
    static readonly FactsDocument pack = new(new FactsId("Pack.Handlers"), ProjectFacts.CurrentFormat, types: [
        Outside(iBus),
        Local(handler, "/_/Pack/Handler.cs", Link(RelationKind.Use, iBus), Link(RelationKind.Base, objectType)),
        Outside(objectType),
    ]);

    [Test]
    public void The_types_of_the_runtime_projects_of_a_bundle_are_local_types_of_the_bundle() {
        var core = Bundles().Single(b => b.Assembly == "Core").Document.Types!;

        Assert.That(core.Select(t => $"{t.Ref}, {t.Local}"), Is.EqualTo(new[] {
            "Core.Bus, Core, True", "Core.IBus, Core, True" }));
        Assert.That(core[0].Relations.Single().Target, Is.EqualTo(new TypeRef("Core.IBus", "Core")));
    }

    [Test]
    public void A_type_of_another_bundle_takes_the_name_of_that_bundle() {
        var types = Bundles().Single(b => b.Assembly == "Pack").Document.Types!;

        Assert.That(types.Select(t => $"{t.Ref}, {t.Local}"), Is.EqualTo(new[] {
            "Core.IBus, Core, False", "Pack.Handler, Pack, True", "System.Object, netstandard, False" }));
        Assert.That(types[1].Relations.Select(r => $"{r.Kind} {r.Target}"), Is.EqualTo(new[] {
            "Base System.Object, netstandard", "Use Core.IBus, Core" }));
    }

    [Test]
    public void An_outside_type_keeps_its_base_chain() {
        var attribute = new TypeRef("NUnit.Attribute", "nunit");
        var setUp = new TypeRef("NUnit.SetUp", "nunit");
        var systemAttribute = new TypeRef("System.Attribute", "netstandard");
        var tests = new FactsDocument(new FactsId("Pack.Tests"), ProjectFacts.CurrentFormat, types: [
            Outside(attribute, Link(RelationKind.Base, systemAttribute)),
            Local(new TypeRef("Pack.Test", "Pack.Tests"), "/_/Pack/Test.cs", Link(RelationKind.Attribute, setUp)),
            Outside(systemAttribute),
            Outside(setUp, Link(RelationKind.Base, attribute)),
        ]);

        var types = FactsBundle.Of([new BundleSources("Pack", [tests])]).Single().Document.Types!;

        Assert.That(
            types.Select(t => $"{t.Ref.FullName} {string.Join(",", t.Relations.Select(r => r.Target.FullName))}"),
            Is.EqualTo(new[] {
                "NUnit.Attribute System.Attribute", "NUnit.SetUp NUnit.Attribute",
                "Pack.Test NUnit.SetUp", "System.Attribute ",
            }));
    }

    [Test]
    public void The_references_of_the_projects_take_the_name_of_their_bundle() {
        var handlers = new FactsDocument(new FactsId("Pack.Handlers"), ProjectFacts.CurrentFormat, types: [
            Local(handler, "/_/Pack/Handler.cs"),
        ], references: ["Core.Contracts", "Pack.Handlers", "netstandard"]);

        var bundles = FactsBundle.Of(
            [new BundleSources("Core", [kernel, contracts]), new BundleSources("Pack", [handlers])]);

        var references = bundles.Single(b => b.Assembly == "Pack").Document.References;
        Assert.That(references, Is.EqualTo(new[] { "Core", "netstandard" }));
    }

    static IReadOnlyList<BundleFacts> Bundles() =>
        FactsBundle.Of([new BundleSources("Core", [kernel, contracts]), new BundleSources("Pack", [pack])]);

    static FactsEntry Local(TypeRef type, string path, params Relation[] relations) =>
        new(type, true, [path], FactsTags.None, relations);

    static FactsEntry Outside(TypeRef type, params Relation[] relations) =>
        new(type, false, [], FactsTags.None, relations);

    static Relation Link(RelationKind kind, TypeRef target) => new(kind, target, []);
}
