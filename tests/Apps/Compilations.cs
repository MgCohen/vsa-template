namespace Tests.Apps;

using Microsoft.CodeAnalysis;

public static class Compilations {
    public static IEnumerable<string> PlatformFiles() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);

    public static IEnumerable<MetadataReference> References(IEnumerable<string> files) =>
        files.Distinct(StringComparer.OrdinalIgnoreCase).Select(file => MetadataReference.CreateFromFile(file));

    public static IEnumerable<string> NetStandard20Files(string globalPackages) =>
        Directory.GetFiles(
            Path.Combine(globalPackages, "netstandard.library", "2.0.3", "build", "netstandard2.0", "ref"), "*.dll");
}
