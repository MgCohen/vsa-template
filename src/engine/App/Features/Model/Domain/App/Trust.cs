namespace Umpire.CheckModel;

using System.Collections.Concurrent;

public sealed class Trust {
    readonly Architecture app;
    readonly HelperPlaces helpers;
    readonly ProjectTrust projects;
    readonly Lazy<bool> isBlockCurrent;
    readonly Lazy<bool> isAllSure;
    readonly ConcurrentDictionary<AppType, bool> sure = new();

    internal Trust(Architecture app, FactsSet facts, HelperPlaces helpers) {
        this.app = app;
        this.helpers = helpers;
        projects = new ProjectTrust(
            facts,
            app.Files,
            app.Block,
            () => app.Files.HasNewSources(app),
            name => app.Find(new TypeName(name, "")) is not null);
        OldLibraries = [.. facts.Libraries.Where(l => !Freshness.IsCurrent(l.ProjectFacts.Source, app.Block, app.Files))];
        isBlockCurrent = new(() => app.Inputs.Sources.Files.Count > 0 && OldInputs.Count == 0);
        isAllSure = new(() => projects.AreAllSure);
    }

    public IReadOnlyList<LoadedFacts> OldLibraries { get; }
    public IReadOnlyList<FileMark> OldInputs =>
        [.. app.Inputs.Sources.Files.Concat(app.Inputs.Config.Inputs).Where(mark => !app.Files.IsCurrent(mark, app.Block))];
    public bool IsBlockCurrent => isBlockCurrent.Value;
    public bool IsAllSure => isAllSure.Value;

    public string? BlockProblem => IsBlockCurrent ? null
        : app.Inputs.Sources.Files.Count == 0 ? "the definition file has no sources"
        : $"these files changed: {string.Join(", ", OldInputs.Select(mark => mark.Path))}";

    internal ProjectTrust Projects => projects;

    public bool IsSure(string project) => projects.IsSure(project);

    public bool IsSure(AppType type) => sure.GetOrAdd(type, t => HasSureBases(t) && HasSureNeighbors(t));

    public bool IsSure(TypeName name) => projects.IsSure(name.Assembly)
        && projects.IsFound(name.FullName, name.Assembly)
        && (app.Find(name) is not { } type || IsSure(type));

    public bool AreSure(IEnumerable<TypeName> names) => names.Distinct().All(IsSure);

    bool HasSureBases(AppType type) => projects.IsSure(type.Project)
        && type.Content.Bases.All(b => projects.IsSure(b.Assembly) && projects.IsFound(b.FullName, b.Assembly));

    bool HasSureNeighbors(AppType type) => helpers.NeighborsOf(type) is not { } neighbors
        || !projects.HasMissingProject && neighbors.All(HasSureBases);
}
