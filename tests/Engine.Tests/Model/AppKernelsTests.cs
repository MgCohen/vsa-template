namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class AppKernelsTests {
    const string Entry = "Umpire.Kernels.IAppEntry`1";

    [Test]
    public void The_kernel_chain_comes_from_the_facts_of_the_project_of_the_kernel() {
        var kernel = new TypeName("Sample.AppKernel", "Kernel");
        IReadOnlyList<TypeName> entry = [new TypeName(Entry, "Umpire.Kernels"), kernel];
        var app = Facts("App", "App/SampleApp.cs", new TypeName("Sample.SampleApp", "App"), [entry], [], [kernel]);
        var kernels = Facts("Kernel", "Kernel/AppKernel.cs", kernel, [],
            [new TypeName("Sample.BaseKernel", "Kernel"), new TypeName("Umpire.Kernels.Kernel", "Umpire.Kernels")], []);

        Assert.Multiple(() => {
            Assert.That(AppKernels.Of([app]), Is.EqualTo(new[] { "Sample.AppKernel" }));
            Assert.That(AppKernels.Of([app], [kernels]),
                Is.EqualTo(new[] { "Sample.AppKernel", "Sample.BaseKernel", "Umpire.Kernels.Kernel" }));
        });
    }

    [Test]
    public void An_entry_class_with_no_path_gives_no_kernel() {
        var app = ProjectFacts.Of("App", [], [new FactsEntry(new TypeRef("Sample.SampleApp", "App"), true, [], Tags(), [EntryOf("Sample.AppKernel")])]);

        Assert.That(AppKernels.Of([app]), Is.Empty);
    }

    [Test]
    public void The_entry_class_of_the_first_file_gives_the_kernel() {
        var app = ProjectFacts.Of("App", [new FileFacts("App/A.cs", false), new FileFacts("App/B.cs", false)], [
            new FactsEntry(new TypeRef("Sample.FirstApp", "App"), true, ["App/B.cs"], Tags(), [EntryOf("Sample.SecondKernel")]),
            new FactsEntry(new TypeRef("Sample.SecondApp", "App"), true, ["App/A.cs"], Tags(), [EntryOf("Sample.FirstKernel")]),
        ]);

        Assert.That(AppKernels.Of([app]), Is.EqualTo(new[] { "Sample.FirstKernel" }));
    }

    [Test]
    public void An_outside_row_with_a_base_comes_after_the_local_row_of_the_kernel() {
        var kernel = new TypeRef("Sample.AppKernel", "Kernel");
        var outside = ProjectFacts.Of("Other", [], [
            new FactsEntry(kernel, false, [], Tags(), [new Relation(RelationKind.Base, new TypeRef("Sample.Stale", "Kernel"), [])]),
        ]);
        var app = ProjectFacts.Of("App", [new FileFacts("App/SampleApp.cs", false)], [
            new FactsEntry(new TypeRef("Sample.SampleApp", "App"), true, ["App/SampleApp.cs"], Tags(), [EntryOf(kernel.FullName)]),
        ]);
        var kernels = ProjectFacts.Of("Kernel", [new FileFacts("Kernel/AppKernel.cs", false)], [
            new FactsEntry(kernel, true, ["Kernel/AppKernel.cs"], Tags(), [new Relation(RelationKind.Base, new TypeRef("Sample.BaseKernel", "Kernel"), [])]),
        ]);

        Assert.That(AppKernels.Of([app], [outside, kernels]), Is.EqualTo(new[] { "Sample.AppKernel", "Sample.BaseKernel" }));
    }

    static Relation EntryOf(string kernel) =>
        new(RelationKind.Implements, new TypeRef(Entry, "Umpire.Kernels"), [new TypeRef(kernel, "Kernel")]);

    static IReadOnlyTagSet<TypeTag> Tags() => new TagSet<TypeTag>().Add(TypeTag.Kind.Class).ToReadOnly();

    static ProjectFacts Facts(
        string project, string path, TypeName name, IReadOnlyList<IReadOnlyList<TypeName>> interfaces, IReadOnlyList<TypeName> bases,
        IReadOnlyList<TypeName> arguments) {
        var rows = new FactsRows(project);
        rows.Local(name, Samples.Tags(), new FileFacts(path, false));
        rows.Bases(name, null, [name, .. bases, .. interfaces.Select(i => i[0])], interfaces, arguments);
        return rows.Facts([new FileFacts(path, false)]);
    }
}
