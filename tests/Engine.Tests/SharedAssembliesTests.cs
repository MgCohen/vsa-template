namespace Engine.Tests;

using Facts.Infrastructure;

[Parallelizable(ParallelScope.Self)]
public sealed class SharedAssembliesTests {
    [TestCase("Umpire.Architecture")]
    [TestCase("Umpire.Kernels")]
    [TestCase("umpire.kernels")]
    [TestCase("Umpire.Types")]
    public void The_definition_the_kernel_and_their_libraries_are_shared_with_the_loaded_app(string assembly) =>
        Assert.That(SharedAssemblies.Contains(assembly), Is.True);

    [Test]
    public void An_app_assembly_is_not_shared() =>
        Assert.That(SharedAssemblies.Contains("Notes"), Is.False);
}
