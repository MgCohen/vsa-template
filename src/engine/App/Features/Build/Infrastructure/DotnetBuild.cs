namespace Build.Infrastructure;

using Umpire.IO;

public static class DotnetBuild {
    public static async Task<BuildLog> RunAsync(string project, string? configuration, CancellationToken cancellation) {
        string[] build = configuration is null ? [] : ["-c", configuration];
        var start = ProcessRunner.Dotnet(["build", project, "-nologo", "-p:UmpireCheck=false", .. build]);
        var result = await ProcessRunner.RunAsync(start, cancellation);
        var lines = result.Text.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        return new BuildLog(result.ExitCode, lines);
    }
}
