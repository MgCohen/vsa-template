namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class LineageTests {
    [Test]
    public void A_type_has_the_interfaces_of_each_base_of_its_chain() {
        var counted = TestTypes.Of("App.Counted", "App", "C:/app/Counted.cs").Linked(RelationKind.Implements, "App.ICounted");
        var item = TestTypes.Of("App.Item", "App", "C:/app/Item.cs").Linked(RelationKind.Base, "App.Counted");

        var lineage = new Lineage([item.Type, counted.Type]);

        Assert.That(lineage.Is(item.Type, "App.ICounted"), Is.True);
    }
}
