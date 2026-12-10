using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class DefinitionBuildTests : ShopBuildTests {
    const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
          </ItemGroup>
        </Project>
        """;
    const string WithDefinitionPackage = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa.Definition" PrivateAssets="all" />
          </ItemGroup>
        </Project>
        """;
    const string RootWithDefinitionPackage = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <PackageReference Include="Umpire.Engine" PrivateAssets="all" />
            <PackageReference Include="Umpire.Vsa.Definition" PrivateAssets="all" />
          </ItemGroup>
        </Project>
        """;
    const string Passing = """
        namespace Shop.Definition;

        using Umpire.Vsa.Definition;

        public sealed class ShopDefinition : VsaDefinition;
        """;

    [Test]
    public void A_changed_definition_runs_the_check_again_and_gives_its_finding() {
        Build().EnsureSuccess();

        Write("Definition/ShopDefinition.cs", Failing);

        Assert.That(Build().Output, Does.Contain("warning UMP020303"));
    }

    [TestCase("<TargetFramework>net8.0</TargetFramework>", "Exe")]
    public void A_root_with_another_target_builds_its_definition(string target, string output) {
        WriteRoot($"{target}<OutputType>{output}</OutputType>");

        var build = Build();

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(Definitions("Shop.Definition.dll"), Is.Not.Empty);
    }

    [Test]
    public void A_publish_copies_no_definition() {
        var folder = Path.Combine(Workspace.Root, "published");

        Workspace.Dotnet("publish", "Shop.csproj", "-o", folder).EnsureSuccess();

        Assert.That(Directory.GetFiles(folder, "*Definition*", SearchOption.AllDirectories), Is.Empty);
        Assert.That(Directory.GetFiles(folder, "Shop.dll"), Is.Not.Empty);
    }

    [Test]
    public void The_definitions_of_a_referenced_project_are_in_the_output() {
        WriteTools();
        Write("Shop.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Umpire.Vsa" />
                <PackageReference Include="Umpire.Engine" PrivateAssets="all" />
                <ProjectReference Include="Tools/Tools.csproj" />
              </ItemGroup>
            </Project>
            """);

        var build = Workspace.Dotnet("build", "Shop.csproj");

        Assert.That(build.Output, Does.Not.Contain("UMP030511").And.Not.Contain("UMP030512"));
        Assert.That(Definitions("Tools.Definition.dll"), Is.Not.Empty);
    }

    [TestCase("Definition/ShopDefinition.cs", "warning UMP030308")]
    public void A_definition_with_no_definition_project_gives_a_finding(string file, string finding) {
        DeleteDefinition();
        Write("Shop.csproj", RootWithDefinitionPackage);
        Write(file, Failing);

        Assert.That(Build().Output, Does.Contain(finding));
    }

    IReadOnlyList<string> Definitions(string pattern) =>
        DefinitionEntries.Dlls(Workspace.Dotnet(DefinitionEntries.Arguments("Shop.csproj")).EnsureSuccess(), pattern);

    void DeleteDefinition() => Directory.Delete(Path.Combine(Workspace.Src, "Definition"), recursive: true);

    void WriteRoot(string properties) =>
        Write("Shop.csproj", $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>{properties}</PropertyGroup><ItemGroup>"
            + "<PackageReference Include=\"Umpire.Vsa\" /><PackageReference Include=\"Umpire.Engine\" PrivateAssets=\"all\" />"
            + "</ItemGroup></Project>");

    void WriteTools() {
        Write("Tools/Tools.csproj", Library);
        Write("Tools/Definition/Tools.Definition.csproj", WithDefinitionPackage);
        Write("Tools/Definition/ToolsDefinition.cs", Passing.Replace("Shop", "Tools"));
    }
}
