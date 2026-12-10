namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;

public sealed class SourceTypesTests {
    [Test]
    public void A_local_type_with_no_path_is_not_a_source_type() {
        var facts = ProjectFacts.Of("Sample", [new FileFacts("Ui/Screen.cs", false)], [
            new FactsEntry(new TypeRef("Sample.Screen", "Sample"), true, ["Ui/Screen.cs"], FactsTags.None, []),
            new FactsEntry(new TypeRef("Sample.Hidden", "Sample"), true, [], FactsTags.None, []),
        ]);

        Assert.That(SourceTypes.Of([LoadedFacts.Of(".", facts)]).Local.Select(t => t.Ref.FullName), Is.EqualTo(new[] { "Sample.Screen" }));
    }
}
