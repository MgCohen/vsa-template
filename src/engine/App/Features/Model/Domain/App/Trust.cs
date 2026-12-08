namespace Umpire.CheckModel;

using System.Collections.Concurrent;
using Umpire.Architecture;

public sealed class Trust {
    readonly Architecture model;
    readonly IFileState files;
    readonly string block;
    readonly Lazy<bool> isBlockCurrent;
    readonly ConcurrentDictionary<TypeRef, bool> sure = new();

    internal Trust(Architecture model, FactsSet facts, IReadOnlyList<BaseConflict> conflicts, IFileState files) {
        this.model = model;
        this.files = files;
        block = model.Block;
        Own = facts.Own;
        Saved = facts.Saved;
        Problems = facts.Problems;
        Conflicts = conflicts;
        OldLibraries = [.. facts.Libraries.Where(l => !Freshness.IsCurrent(l.ProjectFacts.Source, block, files))];
        var sources = new SourceScope(block, model.Inputs, facts.All, facts.Saved, model.IsIgnored);
        Projects = new ProjectTrust(facts, files, block, () => files.HasNewSources(sources), model.Declares);
        isBlockCurrent = new(() => model.Inputs.Sources.Files.Count > 0 && OldInputs.Count == 0);
    }

    public IReadOnlyList<LoadedFacts> Own { get; }
    public IReadOnlyList<LoadedFacts> Saved { get; }
    public IReadOnlyList<FactsProblem> Problems { get; }
    public IReadOnlyList<BaseConflict> Conflicts { get; }
    public IReadOnlyList<LoadedFacts> OldLibraries { get; }
    public IReadOnlyList<TypeName> NoFacts { get; init; } = [];
    public IReadOnlyList<SkippedDefinition> SkippedDefinitions { get; init; } = [];
    public IReadOnlyList<FileMark> OldInputs => [.. model.Inputs.Sources.Files.Concat(model.Inputs.Config.Inputs)
        .Where(mark => !files.IsCurrent(mark, block))];
    public bool IsBlockCurrent => isBlockCurrent.Value;
    public bool IsAllSure => Projects.AreAllSure;

    public string? BlockProblem => IsBlockCurrent ? null
        : model.Inputs.Sources.Files.Count == 0 ? "the definition file has no sources"
        : $"these files changed: {string.Join(", ", OldInputs.Select(mark => mark.Path))}";

    internal ProjectTrust Projects { get; }

    public bool IsSure(string project) => Projects.IsSure(project);

    public bool IsSure(TypeRef type) => sure.GetOrAdd(type, t => HasSureBases(t) && HasSureNeighbors(t));

    public IEnumerable<string> OldFiles(LoadedFacts facts) => Freshness.OldFiles(facts, files);

    bool HasSureBases(TypeRef type) => Projects.IsSure(type.Assembly)
        && BasesOf(type).All(b => Projects.IsSure(b.Assembly) && Projects.IsFound(b.FullName, b.Assembly));

    bool HasSureNeighbors(TypeRef type) => model.Map.NeighborsOf(type) is not { } neighbors
        || !Projects.HasMissingProject && neighbors.All(HasSureBases);

    IEnumerable<TypeRef> BasesOf(TypeRef type) => model.Find(type) is { } found ? model.Lineage.Of(found).Skip(1) : [];
}
