namespace Tests.Shared;

using System.Diagnostics;
using Umpire.IO;

public sealed record DotnetResult(string Command, int ExitCode, string Output) {
    public bool Succeeded => ExitCode == 0;

    public DotnetResult EnsureSuccess() =>
        Succeeded ? this : throw new InvalidOperationException($"'{Command}' failed with exit code {ExitCode}:\n{Output}");
}

public static class Dotnet {
    public static string GlobalPackages { get; } =
        Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } packages
            ? packages
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

    public static DotnetResult Run(string workDir, IReadOnlyDictionary<string, string>? env, params string[] args) {
        var result = ProcessRunner.Run(Info(workDir, env, args));
        return new DotnetResult($"dotnet {string.Join(' ', args)}", result.ExitCode, result.Text);
    }

    public static Process Start(string workDir, IReadOnlyDictionary<string, string>? env, params string[] args) {
        var info = Info(workDir, env, args);
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        return ProcessRunner.Start(info);
    }

    static ProcessStartInfo Info(string workDir, IReadOnlyDictionary<string, string>? env, string[] args) {
        var info = ProcessRunner.Dotnet(args, workDir);
        info.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        info.Environment["DOTNET_NOLOGO"] = "1";
        info.Environment["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "0";
        foreach (var (key, value) in env ?? new Dictionary<string, string>()) {
            info.Environment[key] = value;
        }
        return info;
    }
}
