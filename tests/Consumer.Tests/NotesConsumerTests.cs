using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Tests.Shared;

namespace Consumer.Tests;

[Parallelizable(ParallelScope.Children)]
[Category("Package")]
public sealed partial class NotesConsumerTests {
    const string Summary = "umpire-engine: ";
    Workspace workspace = null!;
    DotnetResult clean = null!;
    string builtCopy = null!;

    [OneTimeSetUp]
    public void BuildNotes() {
        workspace = CopyOfNotes();
        UsePackages(workspace.Src);
        clean = workspace.Dotnet("build", "Notes.csproj", "-c", "Release");
        Assert.That(clean.Succeeded, Is.True, clean.Output);
        builtCopy = TempFolder.Create();
        TempFolder.Copy(workspace.Root, builtCopy, _ => false, keepTimes: true);
    }

    [OneTimeTearDown]
    public void Delete() {
        workspace?.Dispose();
        TempFolder.Delete(builtCopy);
    }

    [Test]
    [CancelAfter(20 * 60 * 1000)]
    public async Task NotesBuildsFromThePackagesRunsAndChecksItsArchitecture(CancellationToken ct) {
        Assert.That(clean.Output, Does.Contain(Summary).And.Contain("0 errors"));
        var runtimeDependencies = File.ReadAllText(Path.Combine(workspace.Src, "artifacts", "bin", "Notes", "release", "Notes.deps.json"));
        Assert.That(runtimeDependencies, Does.Contain("\"Umpire/").And.Contain("\"Umpire.Vsa/").And.Contain("\"Umpire.Web/").And.Not.Contain("Umpire.Vsa.Definition").And.Not.Contain("ArchUnitNET").And.Not.Contain("Mono.Cecil"));

        var process = workspace.Start(
            "run", "--project", "Notes.csproj", "-c", "Release", "--no-build", "--no-launch-profile", "--urls", WebApp.AnyPort);
        await using (var app = await WebApp.StartAsync(process, "/api/notebook/list-notes", ct)) {
            using var client = new HttpClient { BaseAddress = app.Url };
            var title = $"consumer note {Guid.NewGuid():N}";
            var created = await client.PostAsJsonAsync("/api/notebook/create-note", new { AuthorId = Guid.NewGuid(), Title = title }, ct);
            Assert.True(
                created.IsSuccessStatusCode, $"POST /api/notebook/create-note gave {created.StatusCode}.\n" + app.Output);

            var page = await client.GetStringAsync("/", ct);
            Assert.That(page, Does.Contain("<h1>Notes</h1>"));
            Assert.That(page, Does.Contain(title));
        }

        var again = Build(workspace.Src).EnsureSuccess();
        Assert.That(again.Output, Does.Contain(Summary).And.Contain("0 errors"), "A build with no change runs the check again.");
        Assert.That(LoadedUmpireAssemblies(), Is.SubsetOf(new[] { "Umpire.Files", "Umpire.Kernels.Definition" }),
            "The test process loads only the helper libraries of Tests.Shared.");
    }

    [Test]
    [CancelAfter(20 * 60 * 1000)]
    public void ATypeThatBreaksARuleFailsTheBuildInErrorModeOnly() {
        var src = Path.Combine(builtCopy, "src");
        var shared = Directory.CreateDirectory(Path.Combine(src, "App", "Features", "Notebook", "Domain", "Shared")).FullName;
        var probe = Path.Combine(shared, "Probe.cs");
        File.WriteAllText(probe, """
            namespace Notes.Features.Notebook.Domain.Shared;

            public sealed class Probe {
                public int Count { get; set; }
            }
            """);
        var finding = $"{probe}(3,21): error UMP020303: Probe is in Domain.Shared";

        var build = Build(src, "-p:UmpireCheckMode=Error");
        Assert.That(build.Succeeded, Is.False, build.Output);
        Assert.That(build.Output, Does.Contain(finding));
        Assert.That(build.Output, Does.Not.Contain("UMP030004"), "A finding is not an engine crash.");

        var warned = Build(src).EnsureSuccess();
        Assert.That(warned.Output, Does.Contain($"{probe}(3,21): warning UMP020303: Probe is in Domain.Shared"));

        var skipped = Build(src, "-p:UmpireCheckMode=Error", "-p:UmpireCheck=false");
        Assert.That(skipped.Succeeded, Is.True, skipped.Output);
        Assert.That(skipped.Output, Does.Not.Contain("UMP020303"), "UmpireCheck=false runs no check.");

        File.Delete(probe);
        Build(src).EnsureSuccess();
    }

    DotnetResult Build(string src, params string[] args) =>
        Dotnet.Run(src, workspace.Env, ["build", "Notes.csproj", "-c", "Release", "--no-restore", .. args]);

    internal static void UsePackages(string root) {
        foreach (var file in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)) {
            var text = SourceVersion().Replace(File.ReadAllText(file), "");
            text = FrameworkReference().Replace(text, "<PackageReference Include=\"$1\" />");
            Assert.That(text, Does.Not.Contain("UmpireFrameworkSourceDir").And.Not.Contain("$(Umpire"));
            File.WriteAllText(file, text);
        }
    }

    static IEnumerable<string> LoadedUmpireAssemblies() => AppDomain.CurrentDomain.GetAssemblies()
        .Select(assembly => assembly.GetName().Name!)
        .Where(name => name.StartsWith("Umpire", StringComparison.Ordinal));

    static Workspace CopyOfNotes() {
        using var notes = FixtureLock.Take("Notes");
        return Workspace.Create(Repo.Path("tests", "Fixtures", "Notes"));
    }

    [GeneratedRegex(@" Version=""\$\(UmpireVersion\)""")]
    private static partial Regex SourceVersion();

    [GeneratedRegex(@"<ProjectReference Include=""\$\(UmpireFrameworkSourceDir\)[^""]*/(Umpire\.[\w.]+)\.csproj"" />")]
    private static partial Regex FrameworkReference();
}
