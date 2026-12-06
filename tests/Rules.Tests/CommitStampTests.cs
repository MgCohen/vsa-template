using System.Diagnostics;
using System.Security.Cryptography;
using Tests.Shared;

namespace Rules.Tests;

// A consumer project with the props of the package Umpire and no props of this repository (#530).
[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class CommitStampTests {
    string root = null!;
    string before = null!;
    string after = null!;

    string Dll => Path.Combine(root, "artifacts", "bin", "App", "debug", "App.dll");

    [OneTimeSetUp]
    public void Build() {
        root = TempFolder.Create();
        File.WriteAllText(Path.Combine(root, "Directory.Build.props"), $"""
            <Project>
              <Import Project="{Repo.Path("src", "packages", "Umpire", "build", "Umpire.props")}" />
              <PropertyGroup>
                <UseArtifactsOutput>true</UseArtifactsOutput>
                <ArtifactsPath>$(MSBuildThisFileDirectory)artifacts</ArtifactsPath>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(root, "App.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <!-- The test reads only the props: no Umpire check after the build. -->
                <AfterMicrosoftNETSdkTargets></AfterMicrosoftNETSdkTargets>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(root, "Item.cs"), "namespace App; public sealed class Item;");
        File.Copy(Repo.Path("global.json"), Path.Combine(root, "global.json"));
        Git("init", "-q");
        Git("remote", "add", "origin", "https://github.com/example/app.git");
        Git("add", "-A");
        Git("commit", "-q", "-m", "one");
        before = BuildHash();
        Git("commit", "-q", "--allow-empty", "-m", "two");
        after = BuildHash();
    }

    [OneTimeTearDown]
    public void Delete() => TempFolder.Delete(root);

    [Test]
    public void A_commit_does_not_change_the_dll() => Assert.That(after, Is.EqualTo(before));

    // An environment value is set before the package props, as a value of a Directory.Build.props file is.
    [TestCase("IncludeSourceRevisionInInformationalVersion")]
    [TestCase("EnableSourceControlManagerQueries")]
    public void A_value_of_the_app_wins(string property) =>
        Assert.That(Property(property, "-p:Configuration=Debug", new Dictionary<string, string> { [property] = "true" }), Is.EqualTo("true"));

    [Test]
    public void A_release_build_keeps_SourceLink() =>
        Assert.That(Property("EnableSourceControlManagerQueries", "-p:Configuration=Release", null), Is.Not.EqualTo("false"));

    string BuildHash() {
        Dotnet.Run(root, null, "build", "App.csproj", "-nodeReuse:false").EnsureSuccess();
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Dll)));
    }

    string Property(string name, string argument, IReadOnlyDictionary<string, string>? env) =>
        Dotnet.Run(root, env, "msbuild", "App.csproj", "-nodeReuse:false", argument, $"-getProperty:{name}").EnsureSuccess().Output.Trim();

    void Git(params string[] args) {
        var info = new ProcessStartInfo("git") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in (string[])["-c", "user.name=test", "-c", "user.email=test@example.com", .. args]) {
            info.ArgumentList.Add(arg);
        }
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.That(process.ExitCode, Is.Zero, output);
    }
}
