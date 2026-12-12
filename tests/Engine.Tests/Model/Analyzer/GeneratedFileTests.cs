namespace CheckModel.Tests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Umpire.CheckModel;
using UmpireEngine;

[Parallelizable(ParallelScope.Self)]
public sealed class GeneratedFileTests {
    [TestCase("Generator/Assembly/Hint.g.cs")]
    [TestCase("obj/Debug/generated/Assembly/Generator/Hint.g.cs")]
    [TestCase("{block}/obj/Debug/generated/Assembly/Generator/Hint.g.cs")]
    [TestCase("{block}/obj/Debug/generated/Assembly/Generator/generated/Hint.g.cs")]
    public void A_partial_type_with_a_generated_part_is_in_the_folder_of_its_written_file(string generated) {
        using var build = new SampleBuild();
        build.Write("Data/Store.cs", "namespace Sample;\n\n\n\n\npublic partial class Store;\n");
        var path = generated.Replace("{block}", build.Block);
        var compilation = build.Compile("Sample", "Data/Store.cs")
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Sample;\npartial class Store;\n", path: path));
        var facts = new CompileFacts(compilation, build.Block, build.Block);
        build.SaveFacts(facts.Full());

        var model = StateModel.Load(StateFiles.Of(build.Block)!, new StateInput(build.Block)).Model;
        var type = model.Types.Select(t => model.Map.Of(t.Ref)).OfType<Instance>().Single();

        Assert.That(type.Files, Has.Count.EqualTo(1));
        Assert.That(BlockPath.Of(build.Block, type.Files[0]), Is.EqualTo("Data/Store.cs"));
    }
}
