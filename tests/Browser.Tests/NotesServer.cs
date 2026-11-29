using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Tests.Shared;

namespace Browser.Tests;

public sealed class NotesServer : IAsyncDisposable {
    readonly Process process;
    readonly StringBuilder output;

    NotesServer(Process process, StringBuilder output, Uri url) {
        this.process = process;
        this.output = output;
        Url = url;
    }

    public static string OutputFolder { get; } = Repo.Path(
        "tests", "Fixtures", "Notes", "artifacts~", "bin", "Notes", new DirectoryInfo(AppContext.BaseDirectory).Name);

    public Uri Url { get; }

    public int ProcessId => process.Id;

    public string Output {
        get {
            lock (output) {
                return output.ToString();
            }
        }
    }

    static TimeSpan StartTimeout => TimeSpan.FromSeconds(60);

    public static async Task<NotesServer> StartAsync() {
        var entry = Path.Combine(OutputFolder, "Notes.dll");
        if (!File.Exists(entry)) {
            throw new FileNotFoundException($"Build tests/Fixtures/Notes first: {entry} is missing.", entry);
        }
        var url = new Uri($"http://127.0.0.1:{FreePort()}/");
        var env = new Dictionary<string, string> {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ASPNETCORE_URLS"] = url.ToString(),
        };
        var process = Dotnet.Start(OutputFolder, env, entry);
        var output = new StringBuilder();
        process.OutputDataReceived += (_, e) => { lock (output) { output.AppendLine(e.Data); } };
        process.ErrorDataReceived += (_, e) => { lock (output) { output.AppendLine(e.Data); } };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var server = new NotesServer(process, output, url);
        try {
            await server.WaitUntilItAnswers();
        } catch {
            await server.DisposeAsync();
            throw;
        }
        return server;
    }

    public async ValueTask DisposeAsync() {
        if (!process.HasExited) {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
        process.Dispose();
    }

    static int FreePort() {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    async Task WaitUntilItAnswers() {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < StartTimeout) {
            if (process.HasExited) {
                throw new InvalidOperationException($"Notes stopped with exit code {process.ExitCode}:\n{Output}");
            }
            try {
                using var response = await http.GetAsync(Url);
                if (response.StatusCode == HttpStatusCode.OK) {
                    return;
                }
            } catch (HttpRequestException) {
            } catch (TaskCanceledException) {
            }
            await Task.Delay(200);
        }
        throw new TimeoutException($"Notes did not answer on {Url} in {StartTimeout.TotalSeconds} s:\n{Output}");
    }
}
