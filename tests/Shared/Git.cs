namespace Tests.Shared;

using Umpire.IO;

public static class Git {
    public static DotnetResult Run(string folder, params string[] args) {
        var result = ProcessRunner.Run(ProcessRunner.Command("git", args, folder));
        var text = result.Succeeded ? result.Output : result.Errors;
        return new DotnetResult($"git {string.Join(' ', args)}", result.ExitCode, text);
    }
}
