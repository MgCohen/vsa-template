using Tests.Shared;

namespace Browser.Tests;

public sealed class NotesServer : IAsyncDisposable {
    readonly WebApp app;

    NotesServer(WebApp app) {
        this.app = app;
    }

    public static string OutputFolder { get; } = Repo.Path(
        "tests", "Fixtures", "Notes", "artifacts", "bin", "Notes", new DirectoryInfo(AppContext.BaseDirectory).Name);

    public Uri Url => app.Url;

    public static async Task<NotesServer> StartAsync() {
        var entry = Path.Combine(OutputFolder, "Notes.dll");
        if (!File.Exists(entry)) {
            throw new FileNotFoundException($"Build tests/Fixtures/Notes first: {entry} is missing.", entry);
        }
        var env = new Dictionary<string, string> {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ASPNETCORE_URLS"] = WebApp.AnyPort,
        };
        return new NotesServer(await WebApp.StartAsync(Dotnet.Start(OutputFolder, env, entry), "/"));
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}
