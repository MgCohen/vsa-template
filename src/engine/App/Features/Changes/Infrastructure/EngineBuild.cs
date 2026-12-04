namespace Changes.Infrastructure;

using System.Reflection;

public static class EngineBuild {
    const string UmpireDlls = "Umpire*.dll";
    static readonly Lazy<string> id = new(Read);

    public static string Id() => id.Value;

    static string Read() {
        var entry = Assembly.GetEntryAssembly()?.ManifestModule.ModuleVersionId.ToString() ?? "";
        var folder = Path.GetDirectoryName(typeof(EngineBuild).Assembly.Location);
        var dlls = folder is { Length: > 0 } && Directory.Exists(folder)
            ? Directory.GetFiles(folder, UmpireDlls).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .Select(dll => Path.GetFileName(dll) + "=" + FileContent.Hash(dll))
            : [typeof(EngineBuild).Assembly.ManifestModule.ModuleVersionId.ToString()];
        return string.Join(",", [entry, .. dlls]);
    }
}
