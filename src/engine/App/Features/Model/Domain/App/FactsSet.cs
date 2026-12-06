namespace Umpire.CheckModel;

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
}