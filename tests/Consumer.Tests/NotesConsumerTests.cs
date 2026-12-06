using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Tests.Shared;

namespace Consumer.Tests;

[Category("Package")]
public sealed partial class NotesConsumerTests {
    const string Summary = "umpire-engine: ";

    [Test]
    [CancelAfter(20 * 60 * 1000)]
    public async Task NotesBuildsFromThePackagesRunsAndChecksItsArchitecture(CancellationToken ct) {
        using var workspace = CopyOfNotes();
        UsePackages(workspace.Src);

        var clean = workspace.Dotnet("build", "Notes.csproj", "-c", "Release", "-nodeReuse:false").EnsureSuccess();
        Assert.That(clean.Output, Does.Contain(Summary).And.Contain("0 errors"));
        var runtimeDependencies = File.ReadAllText(Path.Combine(workspace.Src, "artifacts", "bin", "Notes", "release", "Notes.deps.json"));
        Assert.That(runtimeDependencies, Does.Contain("\"Umpire/").And.Contain("\"Umpire.Vsa/").And.Contain("\"Umpire.Web/").And.Not.Contain("Umpire.Vsa.Definition").And.Not.Contain("ArchUnitNET").And.Not.Contain("Mono.Cecil"));

        var url = $"http://127.0.0.1:{FreePort()}";
        using var app = workspace.Start("run", "--project", "Notes.csproj", "-c", "Release", "--no-build", "--no-launch-profile", "--urls", url);
        var output = new StringBuilder();
        app.OutputDataReceived += (_, e) => { lock (output) { output.AppendLine(e.Data); } };
        app.ErrorDataReceived += (_, e) => { lock (output) { output.AppendLine(e.Data); } };
        app.BeginOutputReadLine();
        app.BeginErrorReadLine();
        try {
            using var client = new HttpClient { BaseAddress = new Uri(url) };
            await WaitUntilStarted(client, app, output, ct);

            var title = $"consumer note {Guid.NewGuid():N}";
            var created = await client.PostAsJsonAsync("/api/notebook/create-note", new { AuthorId = Guid.NewGuid(), Title = title }, ct);
            Assert.True(created.IsSuccessStatusCode, $"POST /api/notebook/create-note gave {created.StatusCode}.\n{output}");

            var page = await client.GetStringAsync("/", ct);
            Assert.That(page, Does.Contain("<h1>Notes</h1>"));
            Assert.That(page, Does.Contain(title));
        } finally {
            app.Kill(entireProcessTree: true);
            await app.WaitForExitAsync(CancellationToken.None);
        }

        var again = Build(workspace).EnsureSuccess();
        Assert.That(again.Output, Does.Contain("UMP030202"), "A build with no change runs the check again.");
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    [CancelAfter(20 * 60 * 1000)]
    public void ATypeThatBreaksARuleFailsTheBuildInErrorModeOnly() {
        using var workspace = CopyOfNotes();
        UsePackages(workspace.Src);
        workspace.Dotnet("build", "Notes.csproj", "-c", "Release", "-nodeReuse:false").EnsureSuccess();

        var shared = Directory.CreateDirectory(Path.Combine(workspace.Src, "App", "Features", "Notebook", "Domain", "Shared")).FullName;
        var probe = Path.Combine(shared, "Probe.cs");
        File.WriteAllText(probe, """
            namespace Notes.Features.Notebook.Domain.Shared;

            public sealed class Probe {
                public int Count { get; set; }
            }
            """);
        var finding = $"{probe}(3,21): error UMP020303: Probe is in Domain.Shared";

        var build = Build(workspace, "-p:UmpireCheckMode=Error");
        Assert.That(build.Succeeded, Is.False, build.Output);
        Assert.That(build.Output, Does.Contain(finding));
        Assert.That(build.Output, Does.Not.Contain("UMP030004"), "A finding is not an engine crash.");

        var warned = Build(workspace).EnsureSuccess();
        Assert.That(warned.Output, Does.Contain($"{probe}(3,21): warning UMP020303: Probe is in Domain.Shared"));

        var skipped = Build(workspace, "-p:UmpireCheckMode=Error", "-p:UmpireCheck=false");
        Assert.That(skipped.Succeeded, Is.True, skipped.Output);
        Assert.That(skipped.Output, Does.Not.Contain("UMP020303"), "UmpireCheck=false runs no check.");

        File.Delete(probe);
        Build(workspace).EnsureSuccess();
    }

    static DotnetResult Build(Workspace workspace, params string[] args) =>
        workspace.Dotnet(["build", "Notes.csproj", "-c", "Release", "--no-restore", "-nodeReuse:false", .. args]);

    internal static void UsePackages(string root) {
        foreach (var file in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)) {
            var text = SourceVersion().Replace(File.ReadAllText(file), "");
            text = FrameworkReference().Replace(text, "<PackageReference Include=\"$1\" />");
            Assert.That(text, Does.Not.Contain("UmpireFrameworkSourceDir").And.Not.Contain("$(Umpire"));
            File.WriteAllText(file, text);
        }
    }

    static async Task WaitUntilStarted(HttpClient client, System.Diagnostics.Process app, StringBuilder output, CancellationToken ct) {
        var until = DateTime.UtcNow.AddMinutes(3);
        var last = "no response";
        while (DateTime.UtcNow < until) {
            Assert.That(app.HasExited, Is.False, $"The app stopped with exit code {(app.HasExited ? app.ExitCode : 0)}.\n{output}");
            using var request = CancellationTokenSource.CreateLinkedTokenSource(ct);
            request.CancelAfter(TimeSpan.FromSeconds(10));
            try {
                using var response = await client.GetAsync("/api/notebook/list-notes", request.Token);
                if (response.StatusCode == HttpStatusCode.OK) {
                    return;
                }
                last = $"status {(int)response.StatusCode} {response.StatusCode}";
            } catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !ct.IsCancellationRequested)) {
                last = $"{e.GetType().Name}: {e.Message}";
            }
            await Task.Delay(500, ct);
        }
        Assert.Fail($"The app did not start in three minutes. The last GET /api/notebook/list-notes gave {last}.\n{output}");
    }

    static Workspace CopyOfNotes() {
        using var notes = FixtureLock.Take("Notes");
        return Workspace.Create(Repo.Path("tests", "Fixtures", "Notes"));
    }

    static int FreePort() {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    [GeneratedRegex(@" Version=""\$\(UmpireVersion\)""")]
    private static partial Regex SourceVersion();

    [GeneratedRegex(@"<ProjectReference Include=""\$\(UmpireFrameworkSourceDir\)[^""]*/(Umpire\.[\w.]+)\.csproj"" />")]
    private static partial Regex FrameworkReference();
}
