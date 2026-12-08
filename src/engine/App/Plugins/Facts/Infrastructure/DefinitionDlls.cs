namespace Facts.Infrastructure;

using Umpire.Config;

public static class DefinitionDlls {
    public const string FolderInBin = "umpire-definitions";
    static readonly string[] runtimePrefixes = ["System.", "Microsoft.Extensions.", "Microsoft.AspNetCore."];

    public static IReadOnlyList<string> Of(string bin, IReadOnlyList<string> definitions) =>
        [.. (definitions.Count > 0 ? definitions : [Path.Combine(bin, FolderInBin)])
            .SelectMany(Dlls)
            .Where(dll => !IsRuntime(Path.GetFileName(dll)))
            .Where(dll => !File.Exists(Path.Combine(bin, Path.GetFileName(dll))))
            .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)];

    public static string FactsOf(string dll) => Path.ChangeExtension(dll, null) + StateLayout.FactsExtension;

    static bool IsRuntime(string file) =>
        runtimePrefixes.Any(prefix => file.StartsWith(prefix, StringComparison.Ordinal));

    static string[] Dlls(string entry) =>
        Directory.Exists(entry) ? Directory.GetFiles(entry, "*.dll") : File.Exists(entry) ? [entry] : [];
}
