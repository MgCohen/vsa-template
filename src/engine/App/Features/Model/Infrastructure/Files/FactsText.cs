namespace Umpire.CheckModel;

using Facts.Infrastructure.Json;

public static class FactsText {
    const int LineWidth = 100;

    public static JsonLines Lines { get; } = new(LineWidth, ["relations"]);

    public static ProjectFacts Read(string text) => FactsReader.Read(Document(text));

    public static FactsDocument Document(string text) {
        var node = JsonFiles.Parse(text);
        var version = JsonFiles.VersionOf(node);
        if (version != ProjectFacts.CurrentFormat) {
            throw new FormatException(
                $"The facts file has the version {version}. This tool reads {ProjectFacts.CurrentFormat}.");
        }
        return FactsForm.Document(JsonFiles.Default.Read<StoredFacts>(node));
    }

    public static string Write(FactsDocument document) => JsonFiles.Default.Write(FactsForm.Stored(document), Lines);
}
