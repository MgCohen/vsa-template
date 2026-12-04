using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class FactsBuildTests : ShopBuildTests {
    const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
          </ItemGroup>
        </Project>
        """;
    const string RootWithLibrary = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="Lib/Lib.csproj" />
            <PackageReference Include="Umpire.Vsa" />
            <PackageReference Include="Umpire.Engine" PrivateAssets="all" />
          </ItemGroup>
        </Project>
        """;
    const string Box = "namespace Shop.Lib;\n\npublic sealed class Box {\n    public int Size() => 1;\n}\n";

    [Test]
    public void A_new_public_member_of_a_referenced_project_compiles_the_user_again_and_the_check_trusts_its_facts() {
        WithLibrary();
        var before = File.GetLastWriteTimeUtc(Facts("Shop"));

        Write("Lib/Box.cs", "namespace Shop.Lib;\n\npublic sealed class Box {\n    public int Size() => 1;\n\n    public int Count() => 2;\n}\n");
        var build = BuildWithNoRestore();

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(File.GetLastWriteTimeUtc(Facts("Shop")), Is.GreaterThan(before), build.Output);
        Assert.That(build.Output, Does.Not.Contain("UMP030803").And.Not.Contain("UMP030805"));
    }

    [Test]
    public void A_changed_method_body_of_a_referenced_project_keeps_the_facts_of_the_user() {
        WithLibrary();
        var before = File.GetLastWriteTimeUtc(Facts("Shop"));

        Write("Lib/Box.cs", Box.Replace("=> 1", "=> 3"));
        var build = BuildWithNoRestore();

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(File.GetLastWriteTimeUtc(Facts("Shop")), Is.EqualTo(before), build.Output);
        Assert.That(build.Output, Does.Not.Contain("UMP030803").And.Not.Contain("UMP030805"));
    }

    [Test]
    public void A_build_with_UmpireSaveFacts_false_writes_no_facts_file() {
        File.Delete(Facts("Shop"));

        var build = BuildWithNoRestore("-p:UmpireSaveFacts=false", "--no-incremental");

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(File.Exists(Facts("Shop")), Is.False, build.Output);

        BuildWithNoRestore("--no-incremental").EnsureSuccess();

        Assert.That(File.Exists(Facts("Shop")), Is.True);
    }

    void WithLibrary() {
        Write("Lib/Lib.csproj", Library);
        Write("Lib/Box.cs", Box);
        Write("Shop.csproj", RootWithLibrary);
        Write("App/Features/Catalog/Domain/Shelf.cs",
            "namespace Shop.Features.Catalog.Domain;\n\npublic sealed class Shelf {\n    public int Size() => new Shop.Lib.Box().Size();\n}\n");
        Build().EnsureSuccess();
    }

    string Facts(string project) => Path.Combine(Workspace.Src, "State", "Facts", project + ".facts.json");
}
