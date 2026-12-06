namespace Umpire.CheckModel.Arch;

using System.Collections.Concurrent;
using Umpire.Architecture;

public sealed class Trust {
    readonly Architecture model;
    readonly ProjectTrust projects;
    readonly ConcurrentDictionary<TypeRef, bool> sure = new();

    internal Trust(Architecture model, ProjectTrust projects) {
        this.model = model;
        this.projects = projects;
    }

    public bool IsSure(TypeRef type) => sure.GetOrAdd(type, t => HasSureBases(t) && HasSureNeighbors(t));

    bool HasSureBases(TypeRef type) => projects.IsSure(type.Assembly)
        && BasesOf(type).All(b => projects.IsSure(b.Assembly) && projects.IsFound(b.FullName, b.Assembly));

    bool HasSureNeighbors(TypeRef type) => model.Map.NeighborsOf(type) is not { } neighbors
        || !projects.HasMissingProject && neighbors.All(HasSureBases);

    IEnumerable<TypeRef> BasesOf(TypeRef type) => model.Find(type) is { } found ? model.Lineage.Of(found).Skip(1) : [];
}
