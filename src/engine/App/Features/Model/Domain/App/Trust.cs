namespace Umpire.CheckModel;

using System.Collections.Concurrent;

public sealed class Trust {
    readonly Architecture app;
    readonly HelperPlaces helpers;
    readonly ConcurrentDictionary<AppType, bool> sure = new();

    internal Trust(Architecture app, HelperPlaces helpers) {
        this.app = app;
        this.helpers = helpers;
    }

    public bool IsAllSure => app.Slim.Trust.IsAllSure;

    ProjectTrust Projects => app.Slim.Trust.Projects;

    public bool IsSure(string project) => Projects.IsSure(project);

    public bool IsSure(AppType type) => sure.GetOrAdd(type, t => HasSureBases(t) && HasSureNeighbors(t));

    public bool IsSure(TypeName name) => Projects.IsSure(name.Assembly)
        && Projects.IsFound(name.FullName, name.Assembly)
        && (app.Find(name) is not { } type || IsSure(type));

    public bool AreSure(IEnumerable<TypeName> names) => names.Distinct().All(IsSure);

    bool HasSureBases(AppType type) => Projects.IsSure(type.Project)
        && type.Content.Bases.All(b => Projects.IsSure(b.Assembly) && Projects.IsFound(b.FullName, b.Assembly));

    bool HasSureNeighbors(AppType type) => helpers.NeighborsOf(type) is not { } neighbors
        || !Projects.HasMissingProject && neighbors.All(HasSureBases);
}
