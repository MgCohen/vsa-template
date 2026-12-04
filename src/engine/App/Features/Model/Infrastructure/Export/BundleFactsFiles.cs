namespace Umpire.CheckModel.Export;

using Umpire.Config;

public static class BundleFactsFiles {
    const char Separator = '|';

    public static IReadOnlyList<string> Write(string sources, string output) {
        var lines = File.ReadAllLines(sources).Select(line => line.Trim().Split(Separator))
            .Where(parts => parts.Length == 2).ToList();
        var missing = lines.Select(parts => parts[1]).Where(file => !File.Exists(file)).ToList();
        if (missing.Count > 0) {
            throw new FileNotFoundException(
                $"The facts files of these projects do not exist: {string.Join(", ", missing)}. "
                + "Build them with the analyzer.");
        }
        var bundles = lines
            .GroupBy(parts => parts[0], StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new BundleSources(group.Key, [.. group
                .OrderBy(parts => parts[1], StringComparer.OrdinalIgnoreCase)
                .Select(parts => FactsText.Document(StateFile.Read(parts[1])))]))
            .ToList();
        Directory.CreateDirectory(output);
        var written = new List<string>();
        foreach (var bundle in FactsBundle.Of(bundles)) {
            var file = Path.Combine(output, bundle.Assembly + StateLayout.FactsExtension);
            StateFile.Save(file, FactsText.Write(bundle.Document));
            written.Add(file);
        }
        return written;
    }
}
