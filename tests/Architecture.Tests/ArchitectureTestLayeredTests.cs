namespace EngineCore.Tests;

extern alias testing;

using Umpire.Architecture;
using global::Tests.Shared;
using testing::Umpire.Architecture;

public sealed class ArchitectureTestLayeredTests : ArchitectureTest<LayeredDefinition> {
    [TestCase("Ui", "Logic", "Allow")]
    [TestCase("Data", "Ui", "Deny")]
    public void The_base_reads_a_definition_with_no_VSA_type(string from, string to, string expected) {
        Assert.That(MayUse(At(from), At(to)).Permission, Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }
}
