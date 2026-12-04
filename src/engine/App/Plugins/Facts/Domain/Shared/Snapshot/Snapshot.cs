namespace Umpire.CheckModel;

public sealed record Snapshot(int Format, string Project, IReadOnlyList<ProjectReference> References, IReadOnlyList<UnplacedType> Unplaced,
    IReadOnlyList<string> NotCompiled, IReadOnlyList<FileFacts> Files, FileMark? Source = null, string? Root = null,
    string? Target = null, string? Block = null, string? ProjectFile = null, IReadOnlyList<TypeFacts>? Externals = null, long Written = 0) {
    public const int CurrentFormat = 5;

    public static Snapshot Of(string project, IEnumerable<FileFacts> files) => new(
        CurrentFormat, project, [], [], [], [.. files.OrderBy(f => f.Path, StringComparer.Ordinal)]);

    public string Write() => FactsWriter.Write(this);
}
