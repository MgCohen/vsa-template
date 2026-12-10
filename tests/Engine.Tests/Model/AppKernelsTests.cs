namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class AppKernelsTests {
    const string Entry = "Umpire.Kernels.IAppEntry`1";

    [Test]
    public void The_kernel_chain_comes_from_the_facts_of_the_project_of_the_kernel() {
        var kernel = new TypeName("Sample.AppKernel", "Kernel");
        var entry = new TypeShape($"{Entry}<Sample.AppKernel>", [new TypeName(Entry, "Umpire.Kernels"), kernel]);
        var app = FactsRows.Of("App", [new CompiledFile("App/SampleApp.cs", false, [Type(new TypeName("Sample.SampleApp", "App"), [entry], [], [kernel])])]);
        var kernels = FactsRows.Of("Kernel", [new CompiledFile("Kernel/AppKernel.cs", false, [Type(kernel, [],
            [new TypeName("Sample.BaseKernel", "Kernel"), new TypeName("Umpire.Kernels.Kernel", "Umpire.Kernels")], [])])]);

        Assert.Multiple(() => {
            Assert.That(AppKernels.Of([app]), Is.EqualTo(new[] { "Sample.AppKernel" }));
            Assert.That(AppKernels.Of([app], [kernels]),
                Is.EqualTo(new[] { "Sample.AppKernel", "Sample.BaseKernel", "Umpire.Kernels.Kernel" }));
        });
    }

    static TypeFacts Type(
        TypeName name, IReadOnlyList<TypeShape> interfaces, IReadOnlyList<TypeName> bases, IReadOnlyList<TypeName> arguments) => new(
        name, new TypeLocation("Sample", 1, 1),
        new TypeContent(TypeKind.Class, MemberAccess.Public, false, false, false, false, false, false, false,
            [], interfaces, interfaces, [name, .. bases, .. interfaces.Select(i => i.Types[0])], arguments, [], [], []),
        []);
}
