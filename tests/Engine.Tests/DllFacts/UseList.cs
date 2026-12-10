namespace Facts.Infrastructure;

using Facts.Domain.Shared;
using Facts.Domain.Shared.Dll;
using Umpire.IO;

sealed class UseList(TypeName owner, string primary) {
    const string CompilerName = "<";

    readonly HashSet<DllUse> found = [];
    readonly List<DllUse> order = [];

    public IReadOnlyList<DllUse> All => order;

    public void Add(IEnumerable<TypeName> targets) {
        foreach (var target in targets) {
            Add(new DllUse(target, primary));
        }
    }

    public void Add(IEnumerable<BodyUse> uses, IReadOnlyList<SourcePoint> points) {
        foreach (var use in uses) {
            var point = PointOf(points, use.Offset);
            var isOwn = point is not null && !IgnoredFolders.IsInBuildOutput(point.File);
            Add(new DllUse(use.Target, isOwn ? point!.File : primary));
        }
    }

    void Add(DllUse use) {
        if (use.Target == owner || use.Target.FullName.Length == 0 || use.Target.FullName.Contains(CompilerName)) {
            return;
        }
        if (found.Add(use)) {
            order.Add(use);
        }
    }

    static SourcePoint? PointOf(IReadOnlyList<SourcePoint> points, int offset) =>
        points.LastOrDefault(p => p.Offset <= offset) ?? (points.Count > 0 ? points[0] : null);
}
