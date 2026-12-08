namespace Umpire.Cli.Plugins.Commands.Infrastructure;

using Umpire.IO;

public static class Dotnet {
    public static readonly TimeSpan StopTime = TimeSpan.FromSeconds(10);

    public static DotnetRun Run(string folder, params string[] args) =>
        Run(ProcessRunner.UserDotnet(args, folder));

    public static DotnetRun RunWithoutNodeReuse(string folder, params string[] args) =>
        Run(ProcessRunner.WithoutNodeReuse(ProcessRunner.UserDotnet(args, folder)));

    public static Task<int> Stream(string folder, IReadOnlyList<string> args, CancellationToken ct) =>
        ChildProcess.Stream(ProcessRunner.UserDotnet([], folder), args, StopTime, ct);

    public static Task<int> StreamWithoutNodeReuse(string folder, IReadOnlyList<string> args, CancellationToken ct) =>
        ChildProcess.Stream(ProcessRunner.WithoutNodeReuse(ProcessRunner.UserDotnet([], folder)), args, StopTime, ct);

    static DotnetRun Run(System.Diagnostics.ProcessStartInfo start) {
        var result = ProcessRunner.Run(start);
        return new DotnetRun(result.ExitCode, result.Text);
    }
}
