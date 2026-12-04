namespace Umpire.CheckModel;

// Pathless: the assemblies whose facts have no source path (the externals of the facts files). The compile check does not place
// their types and does not check a use of a type that no facts file has (IgnoresUnknown), because a kernel body binds by path.
sealed class FactsSet(
    ProjectFacts? current,
    IReadOnlyList<LoadedFacts> own,
    IReadOnlyList<LoadedFacts> others,
    IReadOnlyList<LoadedFacts> libraries,
    IReadOnlyList<FactsProblem> problems) {
    public ProjectFacts? Current { get; } = current;
    public IReadOnlyList<LoadedFacts> Own { get; } = own;
    public IReadOnlyList<LoadedFacts> Libraries { get; } = libraries;
    public IReadOnlyList<LoadedFacts> All => [.. Own, .. others, .. Libraries];
    public IReadOnlyList<LoadedFacts> Saved => [.. Own.Concat(others).Where(s => !ReferenceEquals(s.ProjectFacts, Current))];
    public IReadOnlyList<FactsProblem> Problems { get; } = problems;
    public IReadOnlyCollection<string> Pathless { get; init; } = [];
    public bool IgnoresUnknown { get; init; }
}