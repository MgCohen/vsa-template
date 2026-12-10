namespace Umpire.CheckModel;

sealed class ProjectTrust {
    readonly FactsSet facts;
    readonly IFileState files;
    readonly string block;
    readonly Lazy<bool> hasNewSources;
    readonly Func<string, bool> isKnown;
    readonly HashSet<string> missing;
    readonly HashSet<string> known;
    readonly HashSet<TypeName> unplaced;
    readonly Lazy<HashSet<string>> old;

    public ProjectTrust(
        FactsSet facts, IFileState files, string block, Func<bool> hasNewSources, Func<string, bool> isKnown) {
        this.facts = facts;
        this.files = files;
        this.block = block;
        this.hasNewSources = new(hasNewSources);
        this.isKnown = isKnown;
        HasMissingProject = facts.Problems.Any(p => !p.IsLibrary);
        missing = Names(facts.Problems.Select(p => p.Project));
        known = Names(facts.All.Select(s => s.ProjectFacts.Project));
        unplaced = [.. facts.Saved.SelectMany(s => s.ProjectFacts.Unplaced.Select(n => new TypeName(n.Ref.FullName, s.ProjectFacts.Project)))];
        old = new(FindOld);
    }

    public bool HasMissingProject { get; }

    public bool AreAllSure => missing.Count == 0 && old.Value.Count == 0 && !hasNewSources.Value;

    public bool IsSure(string assembly) => !missing.Contains(assembly)
        && (!known.Contains(assembly) || assembly == facts.Current?.Project || !old.Value.Contains(assembly));

    public bool IsFound(string fullName, string assembly) => isKnown(fullName)
        || unplaced.Contains(new TypeName(fullName, assembly))
        || facts.Saved.All(s => s.ProjectFacts.Project != assembly);

    static HashSet<string> Names(IEnumerable<string> names) => new(names, StringComparer.OrdinalIgnoreCase);

    HashSet<string> FindOld() {
        var found = Names(facts.Libraries.Where(l => !Freshness.IsCurrent(l.ProjectFacts.Source, block, files)).Select(l => l.ProjectFacts.Project));
        var saved = facts.Saved;
        var hasNew = saved.Count > 0 && hasNewSources.Value;
        foreach (var project in saved.Where(project => hasNew || Freshness.OldFiles(project, files).Any())) {
            found.Add(project.ProjectFacts.Project);
        }
        return found;
    }
}
