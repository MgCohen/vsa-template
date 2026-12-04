namespace Umpire.CheckModel;

public static class FactsText {
    public static ProjectFacts Read(string text) {
        var document = JsonReader.Read<FactsDocument>(text);
        return document.Version == ProjectFacts.CurrentFormat
            ? FactsReader.Read(document)
            : throw new FormatException($"The facts file has the version {document.Version}. This tool reads {ProjectFacts.CurrentFormat}.");
    }
}
