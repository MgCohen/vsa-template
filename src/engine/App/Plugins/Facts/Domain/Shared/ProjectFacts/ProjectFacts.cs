namespace Umpire.CheckModel;

public sealed record ProjectFacts(int Format, string Project, IReadOnlyList<ProjectReference> References,
    IReadOnlyList<string> NotCompiled, IReadOnlyList<FileFacts> Files, IReadOnlyList<FactsEntry> Types, FileMark? Source = null,
    string? Root = null, string? Target = null, string? Block = null, string? ProjectFile = null, long Written = 0) {
    public const int CurrentFormat = 11;

    public static ProjectFacts Of(string project, IEnumerable<FileFacts> files, IEnumerable<FactsEntry> types) => new(
        CurrentFormat, project, [], [], [.. files.OrderBy(f => f.Path, StringComparer.Ordinal)], [.. types]);

    public string? Folder { get; init; }

    public IReadOnlyList<string> ReferenceOnly { get; init; } = [];

    public IEnumerable<FactsEntry> Local => Types.Where(t => t.Local);

    public IEnumerable<FactsEntry> Unplaced => Local.Where(t => t.Paths.Count == 0);

    public IEnumerable<FactsEntry> Externals => Types.Where(t => !t.Local && t.Relations.Count > 0 && !IsFramework(t.Ref.Assembly));

    public ILookup<string, FactsEntry> ByPath() =>
        Local.SelectMany(t => t.Paths.Select(path => new PlacedEntry(path, t))).ToLookup(p => p.Path, p => p.Entry, StringComparer.Ordinal);

    static bool IsFramework(string assembly) =>
        assembly is "System" or "netstandard" or "mscorlib"
        || assembly.StartsWith("System.", StringComparison.Ordinal)
        || assembly.StartsWith("Microsoft.", StringComparison.Ordinal);

    sealed record PlacedEntry(string Path, FactsEntry Entry);
}
