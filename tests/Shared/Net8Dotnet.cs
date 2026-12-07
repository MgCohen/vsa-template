namespace Tests.Shared;

using Umpire.IO;

public sealed record Net8Dotnet(string Root) {
    public const string RootVariable = "UMPIRE_NET8_DOTNET_ROOT";

    public string Executable => Path.Combine(Root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

    public static Net8Dotnet? FromVariable() =>
        Environment.GetEnvironmentVariable(RootVariable) is { Length: > 0 } root ? new Net8Dotnet(root) : null;

    public bool HasOnlyNet8Runtime() {
        var runtimes = Path.Combine(Root, "shared", "Microsoft.NETCore.App");
        return File.Exists(Executable) && Directory.Exists(runtimes) && Directory.EnumerateDirectories(runtimes)
            .Select(Path.GetFileName).All(version => version!.StartsWith("8.", StringComparison.Ordinal));
    }

    public IEnumerable<string> Net8Folders(params string[] parts) {
        var parent = Path.Combine([Root, .. parts]);
        return Directory.Exists(parent) ? Directory.EnumerateDirectories(parent, "8.*").Order() : [];
    }

    public DotnetResult Run(string? folder, params string[] arguments) {
        var start = ProcessRunner.Command(Executable, arguments, folder);
        start.Environment["DOTNET_ROOT"] = Root;
        start.Environment["DOTNET_MULTILEVEL_LOOKUP"] = "0";
        var result = ProcessRunner.Run(start);
        return new DotnetResult(string.Join(' ', arguments), result.ExitCode, result.Text);
    }
}
