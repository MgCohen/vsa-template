namespace UmpireEngine;

sealed record PlacedType(IReadOnlyList<string> Files, string First, IReadOnlyList<string> Paths) {
    public bool HasFirst => Has(First);

    public bool Has(string file) => Files.Contains(file, StringComparer.Ordinal);
}
