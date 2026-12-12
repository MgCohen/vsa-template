namespace Tests.Shared;

using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Umpire.IO;

public sealed partial class WebApp : IAsyncDisposable {
    public const string AnyPort = "http://127.0.0.1:0";

    static readonly TimeSpan startLimit = TimeSpan.FromMinutes(3);

    readonly Process process;
    readonly StringBuilder output = new();
    readonly TaskCompletionSource<Uri> listening = new(TaskCreationOptions.RunContinuationsAsynchronously);

    WebApp(Process process) {
        this.process = process;
        process.OutputDataReceived += (_, e) => Add(e.Data);
        process.ErrorDataReceived += (_, e) => Add(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public Uri Url => listening.Task.IsCompletedSuccessfully
        ? listening.Task.Result
        : throw new InvalidOperationException("The app did not log its address.");

    public string Output {
        get {
            lock (output) {
                return output.ToString();
            }
        }
    }

    public static async Task<WebApp> StartAsync(Process process, string readyPath, CancellationToken ct = default) {
        var app = new WebApp(process);
        try {
            await app.WaitUntilItAnswers(readyPath, ct);
        } catch {
            await app.DisposeAsync();
            throw;
        }
        return app;
    }

    public async ValueTask DisposeAsync() {
        ProcessRunner.Stop(process);
        await process.WaitForExitAsync(CancellationToken.None);
        process.Dispose();
    }

    [GeneratedRegex(@"Now listening on: (?<url>http://\S+)")]
    private static partial Regex Listening();

    static async Task<string?> ProblemOf(HttpClient http, Uri url, CancellationToken ct) {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(ct);
        request.CancelAfter(TimeSpan.FromSeconds(10));
        try {
            using var response = await http.GetAsync(url, request.Token);
            return response.StatusCode == HttpStatusCode.OK
                ? null
                : $"status {(int)response.StatusCode} {response.StatusCode}";
        } catch (Exception e) when (
            e is HttpRequestException || (e is OperationCanceledException && !ct.IsCancellationRequested)) {
            return $"{e.GetType().Name}: {e.Message}";
        }
    }

    void Add(string? line) {
        lock (output) {
            output.AppendLine(line);
        }
        if (line is not null && Listening().Match(line) is { Success: true } match) {
            listening.TrySetResult(new Uri(match.Groups["url"].Value));
        }
    }

    async Task WaitUntilItAnswers(string readyPath, CancellationToken ct) {
        using var http = new HttpClient();
        var started = Stopwatch.StartNew();
        var last = "no address";
        while (started.Elapsed < startLimit) {
            if (process.HasExited) {
                await process.WaitForExitAsync(CancellationToken.None);
                throw new InvalidOperationException($"The app stopped with exit code {process.ExitCode}:\n{Output}");
            }
            if (listening.Task.IsCompletedSuccessfully) {
                if (await ProblemOf(http, new Uri(Url, readyPath), ct) is not { } problem) {
                    return;
                }
                last = problem;
            }
            await Task.Delay(200, ct);
        }
        throw new TimeoutException(
            $"The app did not answer in {startLimit.TotalMinutes} min. The last GET {readyPath} gave {last}.\n"
            + Output);
    }
}
