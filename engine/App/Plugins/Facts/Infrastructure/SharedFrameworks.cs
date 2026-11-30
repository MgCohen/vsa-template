namespace Facts.Infrastructure;

using System.Runtime.InteropServices;

public static class SharedFrameworks {
    const string AspNetCore = "Microsoft.AspNetCore.App";

    public static IReadOnlyList<string> Folders() =>
        Web() is { } web ? [Runtime(), web] : [Runtime()];

    // The web framework of the same version as the runtime. A machine can have other majors (for example a .NET 11 preview
    // next to .NET 10), and a web framework of another major does not resolve against this runtime.
    public static string? Web() {
        var runtime = PlatformPolyfills.TrimEndingDirectorySeparator(Runtime());
        var shared = Path.GetDirectoryName(Path.GetDirectoryName(runtime));
        var web = shared is null ? null : Path.Combine(shared, AspNetCore);
        return web is not null && Directory.Exists(web) ? Matching(Directory.GetDirectories(web), VersionOf(runtime)) : null;
    }

    static string? Matching(IReadOnlyList<string> folders, Version runtime) {
        var ordered = folders.OrderByDescending(VersionOf).ToList();
        return ordered.FirstOrDefault(folder => VersionOf(folder) == runtime)
            ?? ordered.FirstOrDefault(folder => VersionOf(folder).Major == runtime.Major)
            ?? ordered.FirstOrDefault();
    }

    static string Runtime() => RuntimeEnvironment.GetRuntimeDirectory();

    static Version VersionOf(string folder) => Version.TryParse(Path.GetFileName(folder), out var version) ? version : new Version();
}
