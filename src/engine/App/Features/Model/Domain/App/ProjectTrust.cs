namespace Umpire.CheckModel;

sealed class ProjectTrust {
    readonly Architecture app;
    readonly FactsSet facts;
    readonly HashSet<string> missing;
    readonly HashSet<string> known;
    readonly HashSet<TypeName> unplaced;
    readonly Lazy<HashSet<string>> old;

    public ProjectTrust(Architecture app, FactsSet facts) {
        this.app = app;
        this.facts = facts;
        missing = Names(facts.Problems.Select(p => p.Project));
        known = Names(facts.All.Select(s => s.ProjectFacts.Project));
        unplaced = [.. facts.Saved.SelectMany(s => s.ProjectFacts.Unplaced.Select(n => new TypeName(n.Name, s.ProjectFacts.Project)))];
        old = new(FindOld);
    }

    public bool AreAllSure => missing.Count == 0 && old.Value.Count == 0 && !app.Files.HasNewSources(app);

    public bool IsSure(string assembly) => !missing.Contains(assembly)
        && (!known.Contains(assembly) || assembly == facts.Current?.Project || !old.Value.Contains(assembly));

    public bool IsFound(TypeName name) => app.Find(name) is not null || unplaced.Contains(name)
        || facts.Saved.All(s => s.ProjectFacts.Project != name.Assembly);

    static HashSet<string> Names(IEnumerable<string> names) => new(names, StringComparer.OrdinalIgnoreCase);

    HashSet<string> FindOld() {
        var found = Names(facts.Libraries.Where(l => !Freshness.IsCurrent(l.ProjectFacts.Source, app.Block, app.Files)).Select(l => l.ProjectFacts.Project));
        var saved = facts.Saved;
        var hasNew = saved.Count > 0 && app.Files.HasNewSources(app);
        foreach (var project in saved.Where(project => hasNew || Freshness.OldFiles(project, app.Files).Any())) {
            found.Add(project.ProjectFacts.Project);
        }
        return found;
    }
}
