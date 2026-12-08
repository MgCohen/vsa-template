using Tests.Shared;

namespace Browser.Tests;

public sealed class NotesServer : IAsyncDisposable {
    readonly WebApp app;
    readonly string copy;

    NotesServer(WebApp app, string copy) {
        this.app = app;
        this.copy = copy;
    }

    public static string OutputFolder { get; } = Repo.Path(
        "tests", "Fixtures", "Notes", "artifacts", "bin", "Notes", Repo.Configuration);

    public Uri Url => app.Url;

    public static async Task<NotesServer> StartAsync() {
        var entry = Path.Combine(OutputFolder, "Notes.dll");
        if (!File.Exists(entry)) {
            throw new FileNotFoundException($"Build tests/Fixtures/Notes first: {entry} is missing.", entry);
        }
        var copy = TempFolder.Create();
        TempFolder.Copy(OutputFolder, copy);
        var env = new Dictionary<string, string> {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ASPNETCORE_URLS"] = WebApp.AnyPort,
        };
        try {
            var start = Dotnet.Start(copy, env, Path.Combine(copy, "Notes.dll"));
            return new NotesServer(await WebApp.StartAsync(start, "/"), copy);
        } catch {
            TempFolder.Delete(copy);
            throw;
        }
    }

    public async ValueTask DisposeAsync() {
        await app.DisposeAsync();
        TempFolder.Delete(copy);
    }
}
