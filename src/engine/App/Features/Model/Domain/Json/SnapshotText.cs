namespace Umpire.CheckModel;

public static class SnapshotText {
    public static Snapshot Read(string text) {
        var document = JsonReader.Read<FactsDocument>(text);
        return document.Version == Snapshot.CurrentFormat
            ? FactsReader.Read(document)
            : throw new FormatException($"The facts file has the version {document.Version}. This tool reads {Snapshot.CurrentFormat}.");
    }
}
