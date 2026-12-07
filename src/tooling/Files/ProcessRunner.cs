namespace Umpire.IO;

using System.ComponentModel;
using System.Diagnostics;

internal static class ProcessRunner {
    const string HostPath = "DOTNET_HOST_PATH";
    const string NoNodeReuse = "MSBUILDDISABLENODEREUSE";
    const string MSBuildPrefix = "MSBuild";

    public static readonly TimeSpan DefaultTimeLimit = TimeSpan.FromMinutes(30);

    public static string DotnetHost() {
        if (Environment.GetEnvironmentVariable(HostPath) is { Length: > 0 } host) {
            return host;
        }
        var file = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
        return (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split([Path.PathSeparator], StringSplitOptions.RemoveEmptyEntries)
            .Select(folder => Path.Combine(folder.Trim('"'), file))
            .FirstOrDefault(File.Exists) ?? "dotnet";
    }

    public static ProcessStartInfo Command(string program, IEnumerable<string> arguments, string? folder = null) =>
        new(program, ProcessArguments.CommandLine(arguments)) {
            UseShellExecute = false,
            WorkingDirectory = folder ?? "",
        };

    public static ProcessStartInfo Dotnet(IEnumerable<string> arguments, string? folder = null) {
        var start = Command(DotnetHost(), arguments, folder);
        foreach (var key in start.Environment.Keys.Where(IsMSBuildValue).ToList()) {
            start.Environment.Remove(key);
        }
        return WithoutNodeReuse(start);
    }

    public static ProcessStartInfo UserDotnet(IEnumerable<string> arguments, string? folder = null) =>
        Command(DotnetHost(), arguments, folder);

    public static ProcessStartInfo WithoutNodeReuse(ProcessStartInfo start) {
        start.Environment[NoNodeReuse] = "1";
        return start;
    }

    public static Process Start(ProcessStartInfo start) =>
        Process.Start(start) ?? throw new InvalidOperationException($"{start.FileName} did not start.");

    public static ProcessResult Run(ProcessStartInfo start, TimeSpan? timeLimit = null) =>
        RunAsync(start, CancellationToken.None, timeLimit).GetAwaiter().GetResult();

    public static async Task<ProcessResult> RunAsync(
        ProcessStartInfo start, CancellationToken cancellation, TimeSpan? timeLimit = null) {
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        var limit = timeLimit ?? DefaultTimeLimit;
        using var process = Start(start);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        wait.CancelAfter(limit);
        try {
            await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
            await Task.WhenAll(output, errors).WaitAsync(wait.Token).ConfigureAwait(false);
        } catch (OperationCanceledException) when (wait.IsCancellationRequested) {
            Stop(process);
            cancellation.ThrowIfCancellationRequested();
            throw new TimeoutException(
                $"'{start.FileName} {start.Arguments}' did not end in {limit}, so the runner stopped it.");
        }
        return new ProcessResult(
            process.ExitCode, await output.ConfigureAwait(false), await errors.ConfigureAwait(false));
    }

    public static void Stop(Process process) {
        try {
            process.Kill(entireProcessTree: true);
        } catch (Exception e) when (e is InvalidOperationException or AggregateException or Win32Exception) {
        }
    }

    static bool IsMSBuildValue(string key) => key.StartsWith(MSBuildPrefix, StringComparison.OrdinalIgnoreCase);
}
