using Tests.Shared;

namespace Rules.Tests;

public abstract class ShopBuildTests {
    protected const string Failing = """
        namespace Shop.Definition;

        using Umpire.Architecture;
        using Umpire.Architecture.Blocks;
        using Umpire.Vsa.Definition;

        public sealed class ShopDefinition : VsaDefinition {
            protected override void Rules(RuleBook rules) => rules.For<App>(Depth.Self).Are<Umpire.Architecture.Traits.Sealed>();
        }
        """;
    BuiltCopy template = null!;

    protected Workspace Workspace { get; private set; } = null!;

    [OneTimeSetUp]
    public void BuildTheTemplate() {
        Workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Shop"));
        File.Delete(Path.Combine(Workspace.Root, "Directory.Build.props"));
        Build().EnsureSuccess();
        template = BuiltCopy.Of(Workspace);
    }

    [SetUp]
    public void Reset() => template.Restore();

    [OneTimeTearDown]
    public void Delete() => Workspace?.Dispose();

    protected static void Passes(DotnetResult build, string finding) {
        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(build.Output, Does.Contain(finding));
    }

    protected static void Fails(DotnetResult build, string finding) {
        Assert.That(build.Succeeded, Is.False, build.Output);
        Assert.That(build.Output, Does.Contain(finding));
    }

    protected DotnetResult Build(params string[] args) => Workspace.Dotnet(["build", "Shop.csproj", "-nodeReuse:false", .. args]);

    protected DotnetResult BuildWithNoRestore(params string[] args) => Build(["--no-restore", .. args]);

    protected void Write(string path, string content) {
        var file = Path.Combine(Workspace.Src, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
