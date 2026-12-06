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

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_changed_definition_runs_the_check_again_and_gives_its_finding() {
        Build().EnsureSuccess();

        Write("Definition/ShopDefinition.cs", Failing);

        Assert.That(Build().Output, Does.Contain("warning UMP020303"));
    }

    [TestCase("<TargetFramework>net8.0</TargetFramework>", "Exe")]
    [TestCase("<TargetFramework>netstandard2.0</TargetFramework>", "Library")]
    [TestCase("<TargetFrameworks>net8.0;net10.0</TargetFrameworks>", "Exe")]
    public void A_root_with_another_target_builds_its_definition(string target, string output) {
        WriteRoot($"{target}<OutputType>{output}</OutputType>");
        if (output == "Library") {
            File.Delete(Path.Combine(Workspace.Src, "App", "Program.cs"));
        }

        var build = Build();

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(Definitions("Shop.Definition.dll"), Is.Not.Empty);
    }

    [Test]
    public void A_removed_definition_project_leaves_the_output() {
        Build().EnsureSuccess();
        DeleteDefinition();

        Build().EnsureSuccess();

        Assert.That(Definitions("Shop.Definition.*"), Is.Empty);
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_build_with_no_pdb_gives_the_same_findings_as_a_build_with_pdb() {
        Write("Definition/ShopDefinition.cs", Failing);
        var withPdb = Findings(Build());
        var artifacts = Path.Combine(Workspace.Src, "artifacts");
        var pdbs = Directory.GetFiles(artifacts, "*.pdb", SearchOption.AllDirectories);
        Assert.That(pdbs, Is.Not.Empty);
        foreach (var pdb in pdbs) {
            File.Delete(pdb);
        }

        var build = Build("-p:DebugType=none", "--no-incremental");

        var bin = Path.Combine(Workspace.Src, "artifacts", "bin");
        Assert.That(Directory.GetFiles(bin, "*.pdb", SearchOption.AllDirectories), Is.Empty);
        Assert.That(withPdb, Has.Some.StartsWith("UMP020303"));
        Assert.That(Findings(build), Is.EqualTo(withPdb));
    }

    [Test]
    public void The_definitions_folder_has_no_pdb() {
        Build().EnsureSuccess();

        Assert.That(Definitions("*.pdb"), Is.Empty);
        Assert.That(Definitions("Shop.Definition.dll"), Is.Not.Empty);
    }

    [Test]
    public void A_publish_copies_no_definition() {
        var folder = Path.Combine(Workspace.Root, "published");

        Workspace.Dotnet("publish", "Shop.csproj", "-o", folder, "-nodeReuse:false").EnsureSuccess();

        Assert.That(Directory.GetFiles(folder, "*Definition*", SearchOption.AllDirectories), Is.Empty);
        Assert.That(Directory.GetFiles(folder, "Shop.dll"), Is.Not.Empty);
    }

    [Test]
    public void A_build_with_an_output_folder_keeps_the_definition_out_of_the_app() {
        var folder = Path.Combine(Workspace.Root, "out");

        Workspace.Dotnet("build", "Shop.csproj", "-o", folder, "-nodeReuse:false").EnsureSuccess();

        Assert.That(File.Exists(Path.Combine(folder, "Shop.Definition.dll")), Is.False);
        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Shop.Definition.dll")), Is.True);
    }

    [Test]
    public void A_build_with_one_output_folder_keeps_the_definition_of_each_project() {
        var folder = Path.Combine(Workspace.Root, "out");
        WriteTools();
        Write("Plain/Plain.csproj", Library);
        Write("Shop.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Umpire.Vsa" />
                <PackageReference Include="Umpire.Engine" PrivateAssets="all" />
                <ProjectReference Include="Tools/Tools.csproj" />
                <ProjectReference Include="Plain/Plain.csproj" />
              </ItemGroup>
            </Project>
            """);

        var build = Workspace.Dotnet("build", "Shop.csproj", "-o", folder, "-nodeReuse:false", "-p:UmpireCheck=false", "-m:1");

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Tools.Definition.dll")), Is.True);
        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Shop.Definition.dll")), Is.True);

        File.Move(Path.Combine(Workspace.Src, "Definition", "Shop.Definition.csproj"), Path.Combine(Workspace.Src, "Definition", "Shop.Rules.csproj"));
        Workspace.Dotnet("build", "Shop.csproj", "-o", folder, "-nodeReuse:false", "-p:UmpireCheck=false", "-m:1").EnsureSuccess();

        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Shop.Definition.dll")), Is.False);
        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Tools.Definition.dll")), Is.True);

        Workspace.Dotnet("build", "Shop.csproj", "-nodeReuse:false", "-p:UmpireCheck=false").EnsureSuccess();

        Assert.That(File.Exists(Path.Combine(folder, "umpire-definitions", "Shop.Rules.dll")), Is.True);
    }

    [Test]
    public void The_definition_below_a_nested_test_project_is_a_definition_of_the_outer_project() {
        Write("App/Packs/X/X.Tests.csproj", Library);
        Write("App/Packs/X/Definition/X.Definition.csproj", WithDefinitionPackage);
        Write("App/Packs/X/Definition/XDefinition.cs", Passing.Replace("Shop", "X"));

        Workspace.Dotnet("build", "Shop.csproj", "-nodeReuse:false", "-p:UmpireCheck=false").EnsureSuccess();

        Assert.That(Definitions("X.Definition.dll"), Is.Not.Empty);
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_definition_derives_from_a_definition_that_the_app_does_not_reference() {
        Write("company/Company.csproj", WithDefinitionPackage);
        Write("company/CompanyDefinition.cs", Failing.Replace("Shop.Definition", "Company")
            .Replace("sealed class ShopDefinition", "class CompanyDefinition"));
        Write("Definition/Shop.Definition.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Umpire.Vsa.Definition" PrivateAssets="all" />
                <ProjectReference Include="../company/Company.csproj" />
              </ItemGroup>
            </Project>
            """);
        Write("Definition/ShopDefinition.cs", """
            namespace Shop.Definition;

            using Company;

            public sealed class ShopDefinition : CompanyDefinition;
            """);

        var build = Build();

        Assert.That(build.Output, Does.Contain("warning UMP020303"));
        Assert.That(Definitions("Company.dll"), Is.Not.Empty);
        Assert.That(File.Exists(Path.Combine(Workspace.Src, "artifacts", "bin", "Shop", "debug", "Company.dll")), Is.False);
    }

    [Test]
    public void The_definition_of_a_nested_root_project_is_not_a_definition_of_the_outer_project() {
        WriteTools();

        var build = Build().EnsureSuccess();

        Assert.That(Definitions("Tools.Definition.dll"), Is.Empty);
        Assert.That(build.Output, Does.Match("Tools.Definition.*warning UMP030513"));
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

        var build = Workspace.Dotnet("build", "Shop.csproj", "-nodeReuse:false");

        Assert.That(build.Output, Does.Not.Contain("UMP030511").And.Not.Contain("UMP030512"));
        Assert.That(Definitions("Tools.Definition.dll").Where(file => file.Contains("Shop")), Is.Not.Empty);
    }

    [TestCase("App/ShopDefinition.cs", "warning UMP030511")]
    [TestCase("App/Packs/X/Definition/ShopDefinition.cs", "warning UMP030511")]
    [TestCase("Definition/ShopDefinition.cs", "warning UMP030308")]
    public void A_definition_with_no_definition_project_gives_a_finding(string file, string finding) {
        DeleteDefinition();
        Write("Shop.csproj", RootWithDefinitionPackage);
        Write(file, Failing);

        Assert.That(Build().Output, Does.Contain(finding));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_definition_in_a_lower_case_folder_is_not_ignored() {
        DeleteDefinition();
        Write("definition/Shop.Definition.csproj", WithDefinitionPackage);
        Write("definition/ShopDefinition.cs", Failing);

        Assert.That(Build().Output, Does.Contain("warning UMP020303"));
    }

    [Test]
    public void A_definition_of_a_pack_that_the_build_loads_gives_no_UMP030513() {
        Write("App/Packs/X/Definition/X.Definition.csproj", WithDefinitionPackage);
        Write("App/Packs/X/Definition/XDefinition.cs", Passing.Replace("Shop", "X"));

        Assert.That(Build().Output, Does.Not.Contain("UMP030513"));
    }

    static IReadOnlyList<string> Findings(DotnetResult build) =>
        [.. System.Text.RegularExpressions.Regex.Matches(build.Output, @"(?:warning|error) (UMP\d+: [^\[\r\n]*)")
            .Select(match => match.Groups[1].Value.Trim())
            .Where(line => !line.StartsWith("UMP030202", StringComparison.Ordinal))
            .Distinct().Order(StringComparer.Ordinal)];

    IReadOnlyList<string> Definitions(string pattern) =>
        [.. Directory.GetFiles(Path.Combine(Workspace.Src, "artifacts", "bin"), pattern, SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(Path.GetDirectoryName(file)) == "umpire-definitions")];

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
