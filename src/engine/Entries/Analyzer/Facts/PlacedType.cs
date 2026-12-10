namespace UmpireEngine;

using Umpire.CheckModel;

sealed record PlacedType(IReadOnlyList<PlacedFile> Files, string First) {
    public bool HasFirst => Has(First);

    public bool Has(string key) => Files.Any(f => f.Key == key);
}

sealed record PlacedFile(string Key, FileFacts File);
