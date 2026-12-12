using Tests.Shared;

namespace Engine.Tests;

public sealed class EmbeddedPdbTests {
    static readonly string Bundle = Shipped("Umpire");
    static readonly string VsaBundle = Shipped("Umpire.Vsa.Kernel", "Umpire.Vsa");

    [Test]
    public void The_shipped_runtime_assembly_holds_no_definition_type() {
        var sources = Engine.Tests.PdbSources.Sources([Bundle]);

        Assert.That(sources.Values.Select(source => source.File), Has.None.Matches<string>(IsDefinitionSource));
    }

    [Test]
    public void The_shipped_core_assembly_holds_no_VSA_type() {
        var sources = Engine.Tests.PdbSources.Sources([Bundle]);

        Assert.That(sources.Keys, Has.None.StartsWith("Umpire.Vsa."));
        Assert.That(sources.Values.Select(source => source.File), Has.None.StartsWith("/_/packs/"));
    }

    [Test]
    public void The_shipped_VSA_assembly_holds_only_the_VSA_kernel_and_the_JS_commands() {
        var files = Engine.Tests.PdbSources.Sources([VsaBundle]).Values.Select(source => source.File)
            .Where(file => !file.StartsWith("/_/packages/Umpire/build/Polyfills~/", StringComparison.Ordinal)).ToList();

        Assert.That(files, Is.Not.Empty.And.All.StartsWith("/_/packs/Vsa/Kernel/")
            .Or.StartsWith("/_/packs/Vsa/Plugins/JsInterop/Commands/"));
        Assert.That(files, Has.None.StartsWith("/_/packs/Vsa/Kernel/Views/"));
    }

    static bool IsDefinitionSource(string file) =>
        (file.StartsWith("/_/architecture/", StringComparison.Ordinal) && !file.StartsWith("/_/architecture/Markers/", StringComparison.Ordinal))
        || file.StartsWith("/_/check/", StringComparison.Ordinal)
        || file.StartsWith("/_/framework/Kernel/Definition/", StringComparison.Ordinal)
        || file.StartsWith("/_/packs/Vsa/Definition/", StringComparison.Ordinal);

    static string Shipped(string assembly) => Shipped(assembly, assembly);

    static string Shipped(string project, string assembly) => Directory
        .GetFiles(Repo.Path("artifacts", "bin", project), $"{assembly}.dll", SearchOption.AllDirectories)
        .OrderByDescending(File.GetLastWriteTimeUtc).First();
}
