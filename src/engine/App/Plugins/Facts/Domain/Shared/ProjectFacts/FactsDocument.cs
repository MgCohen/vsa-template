namespace Umpire.CheckModel;

using Umpire.Vsa.Domain;

public sealed class FactsDocument : Entity<FactsId> {
    public FactsDocument(
        FactsId id, int version, string? projectFile = null, IReadOnlyList<string>? notCompiled = null,
        IReadOnlyList<string>? filesWithNoType = null, IReadOnlyList<FactsEntry>? types = null,
        IReadOnlyList<string>? references = null) {
        Id = id;
        Version = version;
        ProjectFile = projectFile;
        NotCompiled = notCompiled;
        FilesWithNoType = filesWithNoType;
        Types = types;
        References = references;
    }

    public int Version { get; }

    public string? ProjectFile { get; }

    public IReadOnlyList<string>? NotCompiled { get; }

    public IReadOnlyList<string>? FilesWithNoType { get; }

    public IReadOnlyList<FactsEntry>? Types { get; }

    public IReadOnlyList<string>? References { get; }
}
