namespace CheckModel.Tests;

using Umpire.CheckModel;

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

    static ProjectFacts Facts(
        string project, string path, TypeName name, IReadOnlyList<IReadOnlyList<TypeName>> interfaces, IReadOnlyList<TypeName> bases,
        IReadOnlyList<TypeName> arguments) {
        var rows = new FactsRows(project, [name]);
        rows.Local(name, Samples.Tags(), [path]);
        rows.Bases(name, null, [name, .. bases, .. interfaces.Select(i => i[0])], interfaces, arguments);
        return rows.Facts([new FileFacts(path, false)]);
    }
}
