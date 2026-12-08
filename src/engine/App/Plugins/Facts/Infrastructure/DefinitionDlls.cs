namespace Facts.Infrastructure;

using Umpire.Config;

public static class DefinitionDlls {
    public const string FolderInBin = "umpire-definitions";
    static readonly string[] RuntimePrefixes = ["System.", "Microsoft.Extensions.", "Microsoft.AspNetCore."];

    public static IReadOnlyList<string> Of(string bin, IReadOnlyList<string> definitions) =>
        [.. (definitions.Count > 0 ? definitions : [Path.Combine(bin, FolderInBin)])
            .SelectMany(entry => Directory.Exists(entry) ? Directory.GetFiles(entry, "*.dll") : File.Exists(entry) ? [entry] : [])
            .Where(dll => !RuntimePrefixes.Any(prefix => Path.GetFileName(dll).StartsWith(prefix, StringComparison.Ordinal)))
            .Where(dll => !File.Exists(Path.Combine(bin, Path.GetFileName(dll))))
            .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)];

    public static string FactsOf(string dll) => Path.ChangeExtension(dll, null) + StateLayout.FactsExtension;
}
