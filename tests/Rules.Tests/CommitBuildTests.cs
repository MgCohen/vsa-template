using System.Security.Cryptography;
using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Build")]
public sealed class CommitBuildTests {
    string root = null!;
    string before = null!;
    string after = null!;

    string App => Path.Combine(root, "App");

    string AppWithOwnValues => Path.Combine(root, "AppWithOwnValues");

    [OneTimeSetUp]
    public void Build() {
        root = TempFolder.Create();
        WriteConsumerProject(App, "");
        WriteConsumerProject(AppWithOwnValues, """
            <PropertyGroup>
              <IncludeSourceRevisionInInformationalVersion>true</IncludeSourceRevisionInInformationalVersion>
              <EnableSourceControlManagerQueries>true</EnableSourceControlManagerQueries>
            </PropertyGroup>
            """);
        RunGit("init", "-q");
        RunGit("remote", "add", "origin", "https://github.com/example/app.git");
        RunGit("add", "-A");
        RunGit("commit", "-q", "-m", "one");
        before = FullBuildHash();
        RunGit("commit", "-q", "--allow-empty", "-m", "two");
        after = FullBuildHash();
    }

    [OneTimeTearDown]
    public void Delete() => TempFolder.Delete(root);

    [Test]
    public void A_commit_does_not_change_the_dll_of_a_consumer() => Assert.That(after, Is.EqualTo(before));

    [TestCase("IncludeSourceRevisionInInformationalVersion")]
    [TestCase("EnableSourceControlManagerQueries")]
    public void A_value_in_the_Directory_Build_props_of_the_app_wins(string property) =>
        Assert.That(Property(AppWithOwnValues, property, "-p:Configuration=Debug"), Is.EqualTo("true"));

    [Test]
    public void A_release_build_keeps_SourceLink() =>
        Assert.That(Property(App, "EnableSourceControlManagerQueries", "-p:Configuration=Release"), Is.EqualTo("true"));

    static void WriteConsumerProject(string folder, string ownValues) {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Directory.Build.props"), $"""
            <Project>
              {ownValues}
              <Import Project="{Repo.Path("src", "packages", "Umpire", "build", "Umpire.props")}" />
              <PropertyGroup>
                <UseArtifactsOutput>true</UseArtifactsOutput>
                <ArtifactsPath>$(MSBuildThisFileDirectory)artifacts</ArtifactsPath>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(folder, "App.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <AfterMicrosoftNETSdkTargets></AfterMicrosoftNETSdkTargets>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(folder, "Item.cs"), "namespace App; public sealed class Item;");
        File.Copy(Repo.Path("global.json"), Path.Combine(folder, "global.json"));
    }

    static string Property(string folder, string name, string argument) =>
        Dotnet.Run(folder, null, "msbuild", "App.csproj", argument, $"-getProperty:{name}").EnsureSuccess()
            .Output.Trim();

    string FullBuildHash() {
        TempFolder.Delete(Path.Combine(App, "artifacts"));
        Dotnet.Run(App, null, "build", "App.csproj").EnsureSuccess();
        var dll = Path.Combine(App, "artifacts", "bin", "App", "debug", "App.dll");
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dll)));
    }

    void RunGit(params string[] args) {
        string[] settings = [
            "-c", "user.name=test", "-c", "user.email=test@example.com",
            "-c", "commit.gpgsign=false", "-c", "core.hooksPath=",
        ];
        var result = Git.Run(root, [.. settings, .. args]);
        Assert.That(result.ExitCode, Is.Zero, result.Output);
    }
}
