namespace Umpire.CheckModel;

// Pathless: the assemblies whose facts have no source path (the externals of the snapshots). The compile check does not place
// their types and does not check a use of a type that no snapshot has (IgnoresUnknown), because a kernel body binds by path.
sealed class SnapshotSet(
    Snapshot? current,
    IReadOnlyList<LoadedSnapshot> own,
    IReadOnlyList<LoadedSnapshot> others,
    IReadOnlyList<LoadedSnapshot> libraries,
    IReadOnlyList<SnapshotProblem> problems) {
    public Snapshot? Current { get; } = current;
    public IReadOnlyList<LoadedSnapshot> Own { get; } = own;
    public IReadOnlyList<LoadedSnapshot> Libraries { get; } = libraries;
    public IReadOnlyList<LoadedSnapshot> All => [.. Own, .. others, .. Libraries];
    public IReadOnlyList<LoadedSnapshot> Saved => [.. Own.Concat(others).Where(s => !ReferenceEquals(s.Snapshot, Current))];
    public IReadOnlyList<SnapshotProblem> Problems { get; } = problems;
    public IReadOnlyCollection<string> Pathless { get; init; } = [];
    public bool IgnoresUnknown { get; init; }
}